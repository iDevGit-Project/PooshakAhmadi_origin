#nullable enable
using System.ComponentModel;
using System.Security.Claims;
using Gbook.Domain.Common;
using Gbook.Domain.Context;
using Gbook.Domain.Entities;
using Gbook.Web.Areas.Administrator.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Application.Payments;
using PooshakAhmadi.Domain.Enums;
using PooshakAhmadi.Infrastructure.Payments;
using State = PooshakAhmadi.Domain.Enums.PaymentTransactionStatus;
using Event = PooshakAhmadi.Domain.Enums.PaymentTransactionEventType;

namespace Gbook.Web.Areas.Administrator.Controllers;

[DisplayName("مدیریت پرداخت")]
[Authorize(Roles = SystemRoles.Developer + "," + SystemRoles.SuperAdmin + "," + SystemRoles.Admin)]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PaymentsController(ApplicationDbContext db, IActionDescriptorCollectionProvider actions,
    [FromKeyedServices(ZarinPalGateway.GatewayName)] IPaymentGateway gateway,
    ZarinPalSettings settings, ICheckoutPaymentService payments) : AdminBaseController
{
    private const string Managers = SystemRoles.Developer + "," + SystemRoles.SuperAdmin;
    private const string Migration = "20261221165626_PaymentTransactionsAndHistory";

    private async Task<bool> ReadyAsync(CancellationToken ct) =>
        (await db.Database.GetAppliedMigrationsAsync(ct)).Contains(Migration);

    [HttpGet, DisplayName("فهرست و جست‌وجوی تراکنش‌ها")]
    public async Task<IActionResult> Index([FromQuery] OrderFilters filters, State? state, bool? sandbox,
        int pageNumber = 1, CancellationToken ct = default, bool closedTests = false)
    {
        if (pageNumber < 1 || pageNumber > int.MaxValue / 20) return BadRequest();
        ViewData["ClosedTests"] = closedTests;
        var dates = filters.ValidateRange(ModelState);
        var term = OrderFilters.LatinDigits(filters.SearchTerm?.Trim() ?? "");
        if (term.Length > 100) ModelState.AddModelError("SearchTerm", "حداکثر ۱۰۰ نویسه مجاز است.");
        var ready = await ReadyAsync(ct);
        if (!ready || !ModelState.IsValid)
            return View(new PaymentList(filters, state, sandbox, 1, 0, [], ready));

        var query = db.PaymentTransactions.AsNoTracking().AsQueryable();
        if (term.Length > 0)
            query = query.Where(p => p.Order.OrderNumber.Contains(term) || p.RefId == term);
        if (closedTests)
            query = query.Where(p => p.IsSandbox && p.Status == State.Expired && p.FinalizedAt != null);
        if (state == State.RequiresReview)
            query = query.Where(p => p.Status == State.RequiresReview ||
                (p.Status == State.Redirected && p.CallbackStatus == "NOK" && p.FinalizedAt == null));
        else if (state.HasValue) query = query.Where(p => p.Status == state.Value);
        if (sandbox.HasValue) query = query.Where(p => p.IsSandbox == sandbox.Value);
        if (dates.From.HasValue) query = query.Where(p => p.CreatedAt >= dates.From.Value);
        if (dates.To.HasValue) query = query.Where(p => p.CreatedAt <= dates.To.Value);
        var count = await query.CountAsync(ct);
        var page = Math.Min(pageNumber, Math.Max(1, (int)Math.Ceiling(count / 20d)));
        var rows = await query.Include(p => p.Order).OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.Id).Skip((page - 1) * 20).Take(20).ToListAsync(ct);
        return View(new PaymentList(filters, state, sandbox, page, count, rows, true));
    }

    [HttpGet, DisplayName("جزئیات و تاریخچهٔ تراکنش")]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        if (id <= 0 || !await ReadyAsync(ct)) return NotFound();
        var payment = await db.PaymentTransactions.AsNoTracking().Include(p => p.Order)
            .Include(p => p.History).SingleOrDefaultAsync(p => p.Id == id, ct);
        return payment == null ? NotFound() : View(new PaymentDetails(payment, CanInquire(payment)));
    }

    [HttpGet, RequireHttps, Authorize(Roles = Managers), DisplayName("مدیریت تنظیمات و فعال‌سازی زرین‌پال")]
    public async Task<IActionResult> Settings(CancellationToken ct) =>
        View(new GatewayStatusView(settings.Enabled, gateway.IsSandbox, gateway.CanRequest, await ReadyAsync(ct),
            settings.Readable, settings.HasMerchant, settings.Revision,
            User.IsInRole(SystemRoles.Developer) ? settings.Callback : null));

    [HttpPost, ActionName(nameof(Settings)), Authorize(Roles = Managers), RequireHttps]
    [DisplayName("مدیریت تنظیمات و فعال‌سازی زرین‌پال")]
    [RequestSizeLimit(16384)]
    public async Task<IActionResult> SaveSettings(CancellationToken ct)
    {
        // Do not model-bind or echo credentials, even when validation fails.
        var form = await Request.ReadFormAsync(ct);
        if (!Guid.TryParseExact(form["revision"].ToString(), "D", out var revision) ||
            form["enabled"].ToString() is not ("" or "true") ||
            form["generate"].ToString() is not ("" or "true") ||
            form["merchant"].Count > 1 || form["callback"].Count > 1)
            return BadRequest();

        var developer = User.IsInRole(SystemRoles.Developer);
        if (!developer && (form.ContainsKey("merchant") || form.ContainsKey("callback") ||
            form.ContainsKey("generate"))) return Forbid();

        IActionResult ReturnToForm(string message)
        {
            TempData["GatewayError"] = message;
            return RedirectToAction(nameof(Settings));
        }

        var enable = form["enabled"] == "true";
        var generate = form["generate"] == "true";
        var merchant = form["merchant"].ToString().Trim();
        var callback = form["callback"].ToString().Trim();
        if (!gateway.IsSandbox || !settings.Readable)
            return ReturnToForm("ذخیره تنظیمات آزمایشی در این محیط امکان‌پذیر نیست.");
        if (generate && merchant.Length > 0)
            return ReturnToForm("برای پذیرنده فقط یکی از دو روش ورود شناسه یا تولید خودکار را انتخاب کنید.");

        var ready = await ReadyAsync(ct);
        if (enable && !ready)
            return ReturnToForm("فعال‌سازی به آماده بودن جداول پرداخت نیاز دارد.");
        if ((generate || merchant.Length > 0) && settings.HasMerchant)
        {
            if (settings.Enabled)
                return ReturnToForm("برای جایگزینی شناسه، ابتدا پذیرش پرداخت جدید را غیرفعال و ذخیره کنید.");
            if (!ready || await db.PaymentTransactions.AnyAsync(p => p.IsSandbox && p.Gateway == gateway.Name &&
                p.FinalizedAt == null, ct))
                return ReturnToForm("تا بررسی و تعیین تکلیف تراکنش‌های باز، تغییر شناسه امکان‌پذیر نیست.");
        }

        var error = settings.Save(revision, enable,
            generate ? Guid.NewGuid().ToString("D") : merchant.Length == 0 ? null : merchant,
            callback.Length == 0 || callback == settings.Callback ? null : callback);
        if (error != null) return ReturnToForm(error);

        TempData["GatewaySaved"] = enable ? "پذیرش پرداخت آزمایشی فعال شد." :
            "تنظیمات ذخیره شد. پذیرش پرداخت جدید غیرفعال است.";
        return RedirectToAction(nameof(Settings));
    }

    private bool CanInquire(PaymentTransaction p) =>
        !SandboxClosure.IsClosed(p) && gateway.CanReconcile && gateway.IsSandbox && p.IsSandbox && p.Gateway == gateway.Name &&
        ZarinPalGateway.IsAuthority(p.Authority) && p.Status is not (State.Verifying or State.VerificationPending)
        && (!p.LastInquiryAt.HasValue || p.LastInquiryAt <= DateTime.UtcNow.AddMinutes(-1));

    [HttpPost, Authorize(Roles = Managers), DisplayName("استعلام وضعیت از زرین‌پال")]
    public Task<IActionResult> Inquiry(int id, string version, CancellationToken ct) =>
        ManageAsync(id, version, null, ct);

    [HttpPost, Authorize(Roles = Managers), DisplayName("ثبت یادداشت بررسی تراکنش")]
    public Task<IActionResult> Review(int id, string version, string? note, CancellationToken ct, bool closeSandbox = false)
    {
        if (string.IsNullOrWhiteSpace(note) || note.Length > 1000)
            return Task.FromResult(Feedback(id, "یادداشت باید بین ۱ تا ۱۰۰۰ نویسه باشد."));
        return ManageAsync(id, version, note.Trim(), ct, closeSandbox);
    }

    private IActionResult Feedback(int id, string message)
    {
        TempData["PaymentNotice"] = message;
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<IActionResult> ManageAsync(int id, string version, string? note, CancellationToken ct, bool closeSandbox = false)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actor)) return Forbid();
        var rule = PanelPermissions.Rules(actions).Single(r => r.Key == "Payments.Details");
        if (!(await PanelPermissionFilter.AllowedAsync(db, User, actor, new[] { rule }, ct)).Contains(rule.Key))
            return Forbid();
        if (!await ReadyAsync(ct)) return NotFound();
        if (closeSandbox)
        {
            if (!gateway.IsSandbox || note == null) return Forbid();
            try
            {
                var closed = await SandboxClosure.CloseAsync(db, id, actor, version, note, ct);
                return Feedback(id, closed ? SandboxClosure.Title : "شرایط بستن آزمون برقرار نیست. وضعیت تراکنش را بررسی کنید.");
            }
            catch (DbUpdateConcurrencyException)
            {
                return Feedback(id, "تراکنش هم‌زمان تغییر کرد. دوباره بررسی کنید.");
            }
        }
        var p = await db.PaymentTransactions.Include(p => p.Order).SingleOrDefaultAsync(p => p.Id == id, ct);
        if (p == null) return NotFound();
        if (p.RowVersion == null || Convert.ToBase64String(p.RowVersion) != version)
            return Feedback(id, "تراکنش تغییر کرده است. وضعیت جدید را بررسی کنید.");

        void Append(Event type, GatewayResult? answer = null) =>
            db.PaymentTransactionHistories.Add(new PaymentTransactionHistory
            {
                PaymentTransactionId = p.Id, EventId = Guid.NewGuid(), EventType = type,
                PreviousStatus = p.Status, NewStatus = p.Status, Description = note,
                ActorType = answer == null ? PaymentActorType.Administrator : PaymentActorType.Gateway,
                ActorUserId = answer == null ? actor : null, GatewayCode = answer?.Code, GatewayStatus = answer?.Status
            });

        try
        {
            if (note != null)
            {
                if (!PaymentDisplay.NeedsReview(p)) return Feedback(id, "این تراکنش در صف بررسی نیست.");
                Append(Event.ReviewRequired);
                await db.SaveChangesAsync(ct);
                return Feedback(id, "یادداشت پیگیری ثبت شد.");
            }

            if (!CanInquire(p)) return Feedback(id, "استعلام فعلاً امکان‌پذیر نیست.");
            if (PaymentDisplay.NeedsReview(p) && p.NextInquiryAt.HasValue)
            {
                var result = await payments.ReconcileAsync(id, actor, ct);
                if (p.Order.Status == OrderStatus.Expired && result == PaymentCallbackResult.Pending)
                    return Feedback(id, "مهلت سفارش پایان یافته و رزرو آزاد شده است. پرداخت همچنان نیازمند بررسی است.");
                return Feedback(id, result switch
                {
                    PaymentCallbackResult.Cancelled => "لغو سفارش تأیید و رزرو آزاد شد.",
                    PaymentCallbackResult.Unsuccessful => "پرداخت ناموفق تأیید و رزرو آزاد شد.",
                    PaymentCallbackResult.Verified => "پرداخت تأیید و سفارش نهایی شد.",
                    _ => "تراکنش همچنان نیازمند بررسی است. تاریخچه را بررسی کنید."
                });
            }

            p.LastInquiryAt = DateTime.UtcNow;
            if (p.NextInquiryAt < p.LastInquiryAt) p.NextInquiryAt = p.LastInquiryAt.Value.AddMinutes(1);
            p.InquiryCount++;
            Append(Event.InquiryRequested);
            await db.SaveChangesAsync(ct);
            var answer = await gateway.InquireAsync(p.Authority!, CancellationToken.None);
            await db.Entry(p).ReloadAsync();
            Append(Event.InquiryResult, answer);
            await db.SaveChangesAsync();
            return Feedback(id, answer.Outcome == GatewayOutcome.InquiryReceived
                ? "پاسخ استعلام در تاریخچه ثبت شد. وضعیت مالی تغییر نکرد."
                : "پاسخ قطعی دریافت نشد. وضعیت مالی تغییر نکرد.");
        }
        catch (DbUpdateConcurrencyException)
        {
            return Feedback(id, "تراکنش هم‌زمان تغییر کرد. دوباره بررسی کنید.");
        }
    }
}
