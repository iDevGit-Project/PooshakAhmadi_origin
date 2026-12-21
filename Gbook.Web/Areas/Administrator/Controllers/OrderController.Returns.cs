using System.ComponentModel;
using System.Security.Claims;
using Gbook.Domain.Entities;
using Gbook.Web.Areas.Administrator.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Application.Orders.DTOs;
using PooshakAhmadi.Domain.Enums;

namespace Gbook.Web.Areas.Administrator.Controllers;

public sealed partial class OrderController
{
    [HttpGet]
    [DisplayName("مشاهدهٔ فرم مرجوعی سفارش")]
    public Task<IActionResult> Returns(int id, int pageNumber = 1, int casePage = 1, CancellationToken cancellationToken = default) =>
        OpenReturnsAsync(id, pageNumber, casePage, null, cancellationToken);

    [HttpPost, ValidateAntiForgeryToken, ActionName(nameof(Returns))]
    [DisplayName("پیش‌نمایش مبلغ مرجوعی")]
    public Task<IActionResult> PreviewReturn(int id, int pageNumber, [FromForm] OrderReturnInput input,
        CancellationToken cancellationToken) =>
        id <= 0 ? Task.FromResult<IActionResult>(BadRequest()) : OpenReturnsAsync(id, pageNumber, 1, input, cancellationToken);

    [HttpPost, ValidateAntiForgeryToken]
    [DisplayName("ثبت درخواست مرجوعی")]
    public async Task<IActionResult> RegisterReturn(int id, [FromForm] OrderReturnInput input, CancellationToken ct)
    {
        if (!await CanViewReturnsAsync(ct) || !await CanOpenAsync("Order.Returns", ct) ||
            !int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actor)) return Forbid();
        if (!ModelState.IsValid || id <= 0 || input.Reason is not OrderReturnReason reason || !Enum.IsDefined(reason) ||
            input.Items.Any(i => i.Quantity < 0) || input.Items.Select(i => i.OrderItemId).Distinct().Count() != input.Items.Count ||
            !input.Items.Any(i => i.Quantity > 0) || input.Note?.Trim().Length > 1000)
        {
            ModelState.AddModelError("", "علت، تعداد اقلام و توضیح مرجوعی را بررسی کنید.");
            return id <= 0 ? BadRequest() : await OpenReturnsAsync(id, 1, 1, input, ct);
        }

        try
        {
            await orders.CreateOrderReturnAsync(new CreateOrderReturnRequest(id, input.OperationId, reason, input.Note,
                input.Items.Where(i => i.Quantity > 0).ToDictionary(i => i.OrderItemId, i => i.Quantity)), actor, ct);
            TempData["SuccessMessage"] = "درخواست مرجوعی ثبت شد.";
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (Exception ex) when (ex is DbUpdateException or ArgumentException or InvalidOperationException)
        {
            TempData["ErrorMessage"] = "درخواست ثبت نشد. وضعیت سفارش، مهلت و تعداد باقی‌مانده را بازبینی کنید.";
        }
        return RedirectToAction(nameof(Returns), null, new { id }, "return-cases-title");
    }

    [HttpPost, ValidateAntiForgeryToken]
    [DisplayName("رسیدگی، دریافت کالا و ثبت نتیجهٔ استرداد مرجوعی")]
    public async Task<IActionResult> ChangeReturn(int id, [FromForm] OrderReturnChangeInput input, CancellationToken ct)
    {
        if (!await CanViewReturnsAsync(ct) || !await CanOpenAsync("Order.Returns", ct) ||
            !int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actor)) return Forbid();
        if (id <= 0 || input.ReturnId <= 0) return BadRequest();

        var version = new byte[8];
        if (!ModelState.IsValid || !Enum.IsDefined(input.Target) ||
            !Convert.TryFromBase64String(input.Version ?? "", version, out var length) || length != version.Length ||
            (input.Target == OrderReturnStatus.RefundConfirmed && !input.RefundConfirmed))
        {
            TempData["ErrorMessage"] = "اطلاعات عملیات یا تأیید استرداد کامل نیست. پرونده را بازبینی کنید.";
            return RedirectToAction(nameof(Returns), null, new { id }, "return-cases-title");
        }

        try
        {
            await orders.ChangeOrderReturnAsync(new ChangeOrderReturnRequest(id, input.ReturnId, version, input.Target,
                input.Note, input.WarehouseId, input.Damaged, input.RefundReference), actor, ct);
            TempData["SuccessMessage"] = "وضعیت مرجوعی به‌روز شد.";
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (DbUpdateConcurrencyException)
        {
            TempData["WarningMessage"] = "پرونده یا موجودی تغییر کرده است. آخرین وضعیت را بازبینی کنید.";
        }
        catch (Exception ex) when (ex is DbUpdateException or ArgumentException or InvalidOperationException)
        {
            TempData["ErrorMessage"] = "عملیات مرجوعی ثبت نشد. مرحلهٔ فعلی، انبار و اتصال تنوع‌ها یا اطلاعات استرداد را بررسی کنید.";
        }
        return RedirectToAction(nameof(Returns), null, new { id }, "return-cases-title");
    }

#nullable enable annotations
    private async Task<IActionResult> OpenReturnsAsync(int id, int pageNumber, int casePage, OrderReturnInput? input, CancellationToken ct)
#nullable restore annotations
    {
        if (!await CanViewReturnsAsync(ct)) return Forbid();
        const int pageSize = 20;
        if (id < 0 || pageNumber < 1 || pageNumber > int.MaxValue / pageSize + 1 ||
            casePage < 1 || casePage > int.MaxValue / pageSize + 1) return BadRequest();

        var now = DateTime.UtcNow;
        var earliest = now.AddDays(-OrderReturn.WindowDays);
        var paidDeliveries = db.Orders.AsNoTracking().Where(o => o.IsActive && o.Status == OrderStatus.Delivered &&
            o.IsPaid && o.PaymentStatus == OrderPaymentStatus.Paid && o.PaidAt.HasValue);
        var cases = db.OrderReturns.AsNoTracking().Include(x => x.Items).OrderByDescending(x => x.Id);
        if (id == 0)
        {
            var batch = await paidDeliveries.Where(o => o.DeliveredAt >= earliest && o.DeliveredAt <= now)
                .OrderByDescending(o => o.DeliveredAt).ThenByDescending(o => o.Id)
                .Skip((pageNumber - 1) * pageSize).Take(pageSize + 1)
                .Select(o => new ReturnableOrder(o.Id, o.OrderNumber, o.DeliveredAt!.Value)).ToListAsync(ct);
            var caseBatch = await cases.Include(x => x.Order).Skip((casePage - 1) * pageSize).Take(pageSize + 1).ToListAsync(ct);
            return View(nameof(Returns), new OrderReturnsView(batch.Take(pageSize).ToArray(), pageNumber,
                batch.Count > pageSize, null, null, false, new(), null)
                { Cases = caseBatch.Take(pageSize).ToArray(), CasePage = casePage, HasMoreCases = caseBatch.Count > pageSize });
        }

        var order = await orders.GetOrderByIdAsync(id, ct);
        if (order == null) return NotFound();
        var delivered = await paidDeliveries.Where(o => o.Id == id).Select(o => o.DeliveredAt).SingleOrDefaultAsync(ct);
        var canPreview = delivered >= earliest && delivered <= now;
        var orderCases = await cases.Where(x => x.OrderId == id)
            .Include(x => x.Items).ThenInclude(x => x.OrderItem).Include(x => x.History).AsSplitQuery().ToListAsync(ct);
        var reserved = orderCases.Where(x => x.Status != OrderReturnStatus.Rejected).SelectMany(x => x.Items)
            .GroupBy(x => x.OrderItemId).ToDictionary(g => g.Key, g => g.Sum(x => (long)x.Quantity));
        var existingWarehouses = orderCases.Where(x => x.ReceivingWarehouseId.HasValue)
            .Select(x => x.ReceivingWarehouseId!.Value).Distinct().ToArray();
        var warehouses = await db.Warehouses.AsNoTracking()
            .Where(w => existingWarehouses.Contains(w.Id) ||
                (w.IsActive && w.AllowReturns && w.AllowStockIn && w.OperationalStatus == WarehouseOperationalStatus.Operational))
            .OrderBy(w => w.Title).Select(w => new ReturnWarehouse(w.Id, w.Title,
                w.IsActive && w.AllowReturns && w.AllowStockIn && w.OperationalStatus == WarehouseOperationalStatus.Operational)).ToListAsync(ct);

        decimal? subtotal = null;
        if (input != null && canPreview)
        {
            if (input.Reason is not OrderReturnReason reason || !Enum.IsDefined(reason))
                ModelState.AddModelError("", "علت مرجوعی را انتخاب کنید.");
            if (input.Note?.Trim().Length > 1000)
                ModelState.AddModelError("", "توضیح مرجوعی حداکثر ۱۰۰۰ نویسه است.");

            var lines = order.Items.ToDictionary(i => i.OrderItemId);
            if (input.Items.Count > lines.Count ||
                input.Items.Select(i => i.OrderItemId).Distinct().Count() != input.Items.Count ||
                input.Items.Any(i => !lines.TryGetValue(i.OrderItemId, out var item) || i.Quantity < 0 ||
                    (i.Quantity > 0 && i.Quantity + reserved.GetValueOrDefault(i.OrderItemId) > item.Quantity)) ||
                !input.Items.Any(i => i.Quantity > 0))
            {
                ModelState.AddModelError("", "دست‌کم یک قلم انتخاب کنید. تعداد مرجوعی از تعداد باقی‌ماندهٔ خرید بیشتر نباشد.");
            }
            if (ModelState.IsValid)
                subtotal = input.Items.Sum(i => lines[i.OrderItemId].UnitFinalPrice * i.Quantity);
        }

        return View(nameof(Returns), new OrderReturnsView([], pageNumber, false, order, delivered,
            canPreview, input ?? new OrderReturnInput { OperationId = Guid.NewGuid() }, subtotal)
            { Cases = orderCases, Warehouses = warehouses, ReturnedQuantities = reserved });
    }

    private async Task<bool> CanViewReturnsAsync(CancellationToken ct) =>
        await CanOpenAsync("Order.Index", ct) && await CanOpenAsync("Order.Details", ct);
}
