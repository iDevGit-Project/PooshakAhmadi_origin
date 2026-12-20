using System.Security.Cryptography;
using System.Text.Json;
using Gbook.Web.Models;
using Gbook.Web.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Application.Orders.DTOs;
using PooshakAhmadi.Application.Orders.Interfaces;
using PooshakAhmadi.Application.ShoppingCart.DTOs;
using PooshakAhmadi.Application.ShoppingCart.Interfaces;
using PooshakAhmadi.Domain.Enums;

namespace Gbook.Web.Controllers;

[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CartController(IShoppingCartService carts, ICartCheckoutPreviewService checkout, IOrderService orders,
    ShopCartAccess shopper, IDataProtectionProvider protection) : Controller
{
    private ITimeLimitedDataProtector TicketProtector =>
        protection.CreateProtector("Storefront.Checkout.ConfirmedQuote.v1").ToTimeLimitedDataProtector();

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var access = await shopper.ResolveAsync(HttpContext, ct);
        return View(new ShopCartView(await carts.GetCartAsync(access, ct),
            access.CustomerId.HasValue && ShopCartAccess.ReadGuest(HttpContext) != null));
    }

    [HttpPost]
    public async Task<IActionResult> Add(AddCartItemRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest();
        try
        {
            var access = await shopper.ResolveAsync(HttpContext, ct);
            if (request.SaleMode == SaleMode.Wholesale && !access.CustomerId.HasValue)
                return Forbid();
            var added = await carts.AddItemAsync(access, request, ct);
            if (added.NewGuestToken != null)
                Response.Cookies.Append(ShopCartAccess.GuestCookie, added.NewGuestToken, ShopCartAccess.GuestOptions());
            TempData["SuccessMessage"] = "ردیف به سبد خرید اضافه شد.";
            return RedirectToAction(nameof(Index));
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or DbUpdateConcurrencyException)
        {
            TempData["ErrorMessage"] = "افزودن به سبد ممکن نشد. نوع فروش، قیمت، تعداد و موجودی را بررسی کنید.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    public Task<IActionResult> Update(int id, int quantity, string version, CancellationToken ct) =>
        EditCartAsync(version, (access, row) => carts.UpdateItemQuantityAsync(access,
            new UpdateCartItemQuantityRequest { CartItemId = id, Quantity = quantity, ExpectedRowVersion = row }, ct), ct);

    [HttpPost]
    public Task<IActionResult> Remove(int id, string version, CancellationToken ct) =>
        EditCartAsync(version, (access, row) => carts.RemoveItemAsync(access,
            new RemoveCartItemRequest { CartItemId = id, ExpectedRowVersion = row }, ct), ct);

    [HttpPost]
    public Task<IActionResult> ConvertToRetail(int id, string version, string confirmedPrice, CancellationToken ct)
    {
        if (!decimal.TryParse(confirmedPrice, System.Globalization.NumberStyles.AllowDecimalPoint,
            System.Globalization.CultureInfo.InvariantCulture, out var price) || price <= 0) return Task.FromResult<IActionResult>(BadRequest());
        return EditCartAsync(version, (access, row) => carts.ConvertWholesaleToRetailAsync(access, id, row, price, ct), ct);
    }

    [HttpPost]
    public async Task<IActionResult> Merge(CancellationToken ct)
    {
        var access = await shopper.ResolveAsync(HttpContext, ct);
        var guest = ShopCartAccess.ReadGuest(HttpContext);
        if (!access.CustomerId.HasValue || guest == null) return Forbid();
        try
        {
            await carts.MergeGuestCartAsync(access.CustomerId.Value, guest, ct);
            Response.Cookies.Delete(ShopCartAccess.GuestCookie, ShopCartAccess.GuestOptions());
            TempData["SuccessMessage"] = "سبد مهمان به سبد حساب اضافه شد.";
        }
        catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException or DbUpdateConcurrencyException)
        {
            TempData["ErrorMessage"] = "انتقال سبد مهمان انجام نشد. تعداد و موجودی را بررسی کنید.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Checkout(CancellationToken ct) =>
        View(await PrepareAsync(new(), ct));

    [HttpPost]
    public async Task<IActionResult> PlaceOrder(ShopCheckoutInput input, CancellationToken ct)
    {
        if (!input.Confirmed) ModelState.AddModelError("", "تأیید مبلغ سفارش الزامی است.");
        if (!ModelState.IsValid) return View(nameof(Checkout), await PrepareAsync(input, ct));

        ShopCheckoutTicket? ticket;
        try { ticket = JsonSerializer.Deserialize<ShopCheckoutTicket>(TicketProtector.Unprotect(input.Ticket)); }
        catch (Exception ex) when (ex is CryptographicException or JsonException)
        {
            return await ReconfirmAsync(input, ct);
        }

        var access = await shopper.ResolveAsync(HttpContext, ct);
        if (ticket == null || ticket.Owner != access) return Forbid();
        try
        {
            var order = await orders.CreateOrderAsync(new CreateOrderRequest
            {
                CheckoutOperationId = ticket.OperationId, CartAccess = access, ExpectedCartRowVersion = ticket.Version,
                ConfirmedLines = ticket.Lines, Recipient = input.Recipient, ShippingAddress = input.ShippingAddress
            }, ct);
            TempData["ShopOrderNumber"] = order.OrderNumber;
            return RedirectToAction(nameof(Complete));
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (Exception ex) when (ex is DbUpdateConcurrencyException or InvalidOperationException)
        {
            return await ReconfirmAsync(input, ct);
        }
    }

    [HttpGet]
    public IActionResult Complete() => TempData["ShopOrderNumber"] is string number
        ? View("Complete", number) : RedirectToAction(nameof(Index));

    private async Task<IActionResult> ReconfirmAsync(ShopCheckoutInput input, CancellationToken ct)
    {
        ModelState.Clear();
        ModelState.AddModelError("", "اطلاعات سبد، قیمت یا موجودی تغییر کرده است. جزئیات جدید را بررسی و دوباره تأیید کنید.");
        return View(nameof(Checkout), await PrepareAsync(input, ct));
    }

    private async Task<ShopCheckoutView> PrepareAsync(ShopCheckoutInput input, CancellationToken ct)
    {
        var access = await shopper.ResolveAsync(HttpContext, ct);
        var preview = await checkout.PrepareAsync(access, ct);
        input.Confirmed = false;
        input.Ticket = preview.CanProceed && preview.Cart is { RowVersion.Length: 8 } cart
            ? TicketProtector.Protect(JsonSerializer.Serialize(new ShopCheckoutTicket(access, Guid.NewGuid(), cart.RowVersion,
                cart.Items.Select(i => i.CurrentQuote!).ToArray())), TimeSpan.FromMinutes(15))
            : "";
        ModelState.Remove(nameof(input.Ticket));
        ModelState.Remove(nameof(input.Confirmed));
        return new(preview, input);
    }

    private async Task<IActionResult> EditCartAsync(string version,
        Func<CartAccessContext, byte[], Task<CartSummaryResult>> action, CancellationToken ct)
    {
        if (!ModelState.IsValid || version is not { Length: 12 }) return BadRequest();
        byte[] row;
        try { row = Convert.FromBase64String(version); }
        catch (FormatException) { return BadRequest(); }
        if (row.Length != 8) return BadRequest();

        try
        {
            await action(await shopper.ResolveAsync(HttpContext, ct), row);
            TempData["SuccessMessage"] = "سبد خرید به‌روز شد.";
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (Exception ex) when (ex is DbUpdateConcurrencyException or ArgumentException or KeyNotFoundException or InvalidOperationException)
        {
            TempData["ErrorMessage"] = "تغییر ذخیره نشد. قیمت، موجودی یا نسخهٔ به‌روز سبد را بررسی کنید.";
        }
        return RedirectToAction(nameof(Index));
    }
}
