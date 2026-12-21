using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Domain.Entities;
using PooshakAhmadi.Domain.Enums;
using Gbook.Web.Areas.Administrator.Models;
using Gbook.Domain.Context;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using System.Security.Claims;
using System.ComponentModel;
using Gbook.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PooshakAhmadi.Application.Orders.DTOs;
using PooshakAhmadi.Application.Orders.Interfaces;

namespace Gbook.Web.Areas.Administrator.Controllers;

[DisplayName("مدیریت سفارشات")]
[Authorize(Roles = SystemRoles.Developer + "," + SystemRoles.SuperAdmin + "," + SystemRoles.Admin)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed partial class OrderController(IOrderService orders, ApplicationDbContext db, IActionDescriptorCollectionProvider actions) : AdminBaseController
{
    [HttpGet]
    [DisplayName("مشاهدهٔ فهرست سفارشات")]
    public async Task<IActionResult> Index([FromQuery] OrderFilters filters, [FromQuery] int pageNumber = 1, CancellationToken cancellationToken = default)
    {
        const int pageSize = 20;
        if (pageNumber < 1 || pageNumber > int.MaxValue / pageSize + 1)
            return BadRequest();

        ViewData["Filters"] = filters;
        if (filters.SearchTerm?.Trim().Length > 200)
            ModelState.AddModelError(nameof(filters.SearchTerm), "عبارت جست‌وجو نباید بیش از ۲۰۰ نویسه باشد.");
        var range = filters.ValidateRange(ModelState);
        if (!ModelState.IsValid) return View(new OrderListResult());

        var result = await orders.GetOrdersAsync(new OrderListRequest
        {
            PageNumber = pageNumber,
            PageSize = pageSize,
            SearchTerm = OrderFilters.LatinDigits(filters.SearchTerm?.Trim() ?? string.Empty),
            Status = filters.Status,
            PaymentStatus = filters.PaymentStatus,
            FromDate = range.From,
            ToDate = range.To
        }, cancellationToken);

        if (pageNumber > 1 && pageNumber > result.TotalPages)
        {
            var route = new RouteValueDictionary(filters.RouteValues());
            route[nameof(pageNumber)] = Math.Max(1, result.TotalPages);
            return RedirectToAction(nameof(Index), route);
        }

        ViewData["CanViewDetails"] = await CanOpenAsync("Order.Details", cancellationToken);
        return View(result);
    }

    [HttpGet]
    [DisplayName("مشاهدهٔ جزئیات سفارش و اطلاعات گیرنده")]
    public async Task<IActionResult> Details(int id, [FromQuery] OrderFilters filters, [FromQuery] int pageNumber = 1, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid || id <= 0) return NotFound();

        var order = await orders.GetOrderByIdAsync(id, cancellationToken);
        if (order is null) return NotFound();

        ViewData["CanViewList"] = await CanOpenAsync("Order.Index", cancellationToken);
        ViewData["Filters"] = filters;
        ViewData["PageNumber"] = Math.Max(1, pageNumber);
        var history = await db.OrderStatusHistories.AsNoTracking()
            .Where(item => item.OrderId == id && item.IsActive && !item.IsDeleted)
            .OrderByDescending(item => item.ChangedAt).ThenByDescending(item => item.Id)
            .Select(item => new OrderHistoryEntry(item.PreviousStatus, item.NewStatus, item.ChangedAt,
                item.IsSystemGenerated, item.ChangedByUserId, item.Reason))
            .ToListAsync(cancellationToken);

        OrderStatus? next = null;
        string blocked = null;
        if (await CanOpenAsync("Order.ChangeStatus", cancellationToken))
        {
            next = OrderStatusTransitions.Next(order.Status);
            if (next is null)
                blocked = "برای وضعیت فعلی، مرحلهٔ بعدی قابل ثبت نیست.";
            else if (!order.IsPaid || order.PaymentStatus != OrderPaymentStatus.Paid || !order.PaidAt.HasValue)
                blocked = "تغییر وضعیت به پرداخت تأییدشده نیاز دارد.";
            else if (order.RowVersion is not { Length: 8 })
                blocked = "نسخهٔ معتبر سفارش در دسترس نیست. صفحه را دوباره بارگذاری کنید.";
            else if (order.Status == OrderStatus.Shipped && !order.ShippedAt.HasValue)
                blocked = "تا زمان ثبت تاریخ ارسال، تأیید تحویل امکان‌پذیر نیست.";
        }
        ViewData["Activity"] = new OrderActivity(blocked == null ? next : null, blocked, history);
        return View(order);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [DisplayName("تغییر وضعیت سفارش")]
    public async Task<IActionResult> ChangeStatus([FromForm] ChangeOrderStatusRequest request,
        [FromForm] bool confirmed, [FromQuery] OrderFilters filters, [FromQuery] int pageNumber = 1,
        CancellationToken cancellationToken = default)
    {
        // The global panel filter enforces Order.ChangeStatus. Details access is also required.
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actor) ||
            !await CanOpenAsync("Order.Details", cancellationToken)) return Forbid();
        if (request == null || request.OrderId <= 0) return BadRequest();

        var route = new RouteValueDictionary(filters.RouteValues())
        {
            ["id"] = request.OrderId,
            ["pageNumber"] = Math.Max(1, pageNumber)
        };

        if (!confirmed || !ModelState.IsValid || request.ExpectedRowVersion is not { Length: 8 } ||
            !Enum.IsDefined(request.NewStatus) || request.Reason?.Trim().Length > 1000)
        {
            TempData["ErrorMessage"] = "وضعیت، تأیید تغییر یا توضیح سفارش معتبر نیست. حداکثر طول توضیح ۱۰۰۰ نویسه است.";
            return RedirectToAction(nameof(Details), route);
        }

        var isShipping = request.NewStatus == OrderStatus.Shipped;
        if (isShipping && (string.IsNullOrWhiteSpace(request.TrackingCode) ||
            request.TrackingCode.Trim().Length > ChangeOrderStatusRequest.TrackingCodeMaxLength))
        {
            TempData["ErrorMessage"] = "برای ثبت ارسال، کد رهگیری را با حداکثر ۱۰۰ نویسه وارد کنید.";
            return RedirectToAction(nameof(Details), route);
        }

        try
        {
            await orders.ChangeOrderStatusAsync(request, actor, cancellationToken);
            TempData["SuccessMessage"] = isShipping
                ? "ارسال سفارش و کد رهگیری ثبت شد."
                : $"وضعیت سفارش به «{OrderDisplay.Label(request.NewStatus)}» تغییر کرد.";
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["WarningMessage"] = "تغییر شما به دلیل هم‌زمانی درخواست‌ها ثبت نشد. آخرین وضعیت سفارش را بررسی کنید.";
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or DbUpdateException)
        {
            TempData["ErrorMessage"] = "تغییر وضعیت تأیید نشد. پیش از تلاش دوباره، وضعیت پرداخت و تاریخچهٔ سفارش را بررسی کنید.";
        }
        return RedirectToAction(nameof(Details), route);
    }

    private async Task<bool> CanOpenAsync(string key, CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actor)) return false;
        var rule = PanelPermissions.Rules(actions).SingleOrDefault(item => item.Key == key);
        return rule != null && (await PanelPermissionFilter.AllowedAsync(db, User, actor, new[] { rule }, cancellationToken)).Contains(key);
    }
}
