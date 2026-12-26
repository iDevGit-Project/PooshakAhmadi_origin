using System.Security.Cryptography;
using System.Text.Json;
using Gbook.Web.Models;
using Gbook.Web.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Application.Orders.DTOs;
using PooshakAhmadi.Application.Orders.Interfaces;
using PooshakAhmadi.Application.Payments;
using PooshakAhmadi.Application.ShoppingCart.DTOs;
using PooshakAhmadi.Application.ShoppingCart.Interfaces;
using PooshakAhmadi.Domain.Enums;

namespace Gbook.Web.Controllers;

[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CartController(IShoppingCartService carts, ICartCheckoutPreviewService checkout, IOrderService orders,
    ICheckoutPaymentService payments, ShopCartAccess shopper, IDataProtectionProvider protection, IWebHostEnvironment environment) : Controller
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
    public async Task<IActionResult> ReviewShipping(ShopCheckoutInput input, CancellationToken ct)
    {
        ModelState.Clear();
        return View(nameof(Checkout), await PrepareAsync(input, ct, reviewShipping: true));
    }

    [HttpPost]
    public async Task<IActionResult> PlaceOrder(ShopCheckoutInput input, CancellationToken ct)
    {
        if (!input.Confirmed) ModelState.AddModelError("", "تأیید مبلغ سفارش الزامی است.");
        if (input.ShippingMethodId is not > 0) ModelState.AddModelError("", "روش ارسال را انتخاب کنید.");
        if (!ModelState.IsValid) return View(nameof(Checkout), await PrepareAsync(input, ct));
        if (string.IsNullOrWhiteSpace(input.Ticket)) return await ReconfirmAsync(input, ct);

#nullable enable annotations
        ShopCheckoutTicket? ticket;
#nullable restore annotations
        try { ticket = JsonSerializer.Deserialize<ShopCheckoutTicket>(TicketProtector.Unprotect(input.Ticket)); }
        catch (Exception ex) when (ex is CryptographicException or JsonException)
        {
            return await ReconfirmAsync(input, ct);
        }

        var access = await shopper.ResolveAsync(HttpContext, ct);
        if (ticket == null || ticket.Owner != access) return Forbid();

        var selectedQuote = ticket.ShippingQuotes?.SingleOrDefault(quote => quote.MethodId == input.ShippingMethodId);
        if (selectedQuote == null || ticket.DestinationKey != input.DestinationKey)
            return await ReconfirmAsync(input, ct);

        var destination = ShippingLocations.Find(await ShippingLocations.ReadAsync(environment, ct), input.DestinationKey);
        if (destination is not { } location) return await ReconfirmAsync(input, ct);

        try
        {
            var order = await orders.CreateOrderAsync(new CreateOrderRequest
            {
                CheckoutOperationId = ticket.OperationId, CartAccess = access, ExpectedCartRowVersion = ticket.Version,
                ConfirmedLines = ticket.Lines, Recipient = input.Recipient,
                ConfirmedShipping = new(new(location.Province.Code, location.City.Code), selectedQuote),
                ShippingAddress = new OrderShippingAddressRequest
                {
                    Country = "ایران", Province = location.Province.Name, City = location.City.Label,
                    AddressLine = input.AddressLine.Trim(), PostalCode = input.PostalCode?.Trim()
                }
            }, ct);
            var payment = new ShopPaymentTicket(access, order.CheckoutOperationId, order.OrderNumber, order.TotalAmount);
            TempData["ShopPayment"] = PaymentProtector.Protect(JsonSerializer.Serialize(payment), TimeSpan.FromMinutes(15));
            return RedirectToAction(nameof(Complete));
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException)
        {
            ModelState.AddModelError("", "مشخصات گیرنده، شماره همراه یا نشانی معتبر نیست.");
            return View(nameof(Checkout), await PrepareAsync(input, ct));
        }
        catch (Exception ex) when (ex is DbUpdateConcurrencyException or InvalidOperationException)
        {
            return await ReconfirmAsync(input, ct);
        }
    }

    private ITimeLimitedDataProtector PaymentProtector =>
        protection.CreateProtector("Storefront.Payment.Order.v1").ToTimeLimitedDataProtector();

    [HttpGet]
    public async Task<IActionResult> Complete(CancellationToken ct)
    {
        if (TempData["ShopPayment"] is not string ticket) return RedirectToAction(nameof(Index));
        return await PaymentPageAsync(ticket, false, ct);
    }

    [HttpPost]
    public Task<IActionResult> Pay([FromForm] string ticket, CancellationToken ct) =>
        PaymentPageAsync(ticket, true, ct);

    private async Task<IActionResult> PaymentPageAsync(string ticket, bool submit, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(ticket) || ticket.Length > 4096) return BadRequest();
        ShopPaymentTicket payment;
        try { payment = JsonSerializer.Deserialize<ShopPaymentTicket>(PaymentProtector.Unprotect(ticket)); }
        catch (Exception ex) when (ex is CryptographicException or JsonException)
        {
            return BadRequest("مهلت پرداخت پایان یافته یا درخواست نامعتبر است.");
        }

        var owner = await shopper.ResolveAsync(HttpContext, ct);
        if (payment == null || payment.Owner != owner || (owner.IsGuest && string.IsNullOrEmpty(owner.GuestToken)))
            return Forbid();

        IActionResult Show(string message) => View("Complete", new ShopPaymentView(
            payment.OrderNumber, payment.Total, string.Empty, message));

        if (!payments.IsAvailable) return Show("پرداخت اینترنتی فعلاً فعال نیست.");
        if (!submit) return View("Complete", new ShopPaymentView(
            payment.OrderNumber, payment.Total, ticket, "پرداخت آزمایشی است و وجه واقعی دریافت نمی‌شود."));

        var result = await payments.StartAsync(payment.CheckoutId, owner.CustomerId, payment.Total, ct);
        if (result.State == CheckoutPaymentState.Redirect && result.RedirectUrl != null)
            return Redirect(result.RedirectUrl.AbsoluteUri);

        return Show(result.State switch
        {
            CheckoutPaymentState.NotPayable => "وضعیت سفارش، مبلغ یا مهلت رزرو اجازهٔ پرداخت نمی‌دهد.",
            CheckoutPaymentState.Rejected => "درگاه درخواست پرداخت را نپذیرفت. شماره سفارش را برای پیگیری نگه دارید.",
            CheckoutPaymentState.Unavailable => "پرداخت اینترنتی فعلاً فعال نیست.",
            _ => "درخواست پرداخت ثبت شده است. تا مشخص شدن نتیجه دوباره پرداخت نکنید."
        });
    }

    private async Task<IActionResult> ReconfirmAsync(ShopCheckoutInput input, CancellationToken ct)
    {
        ModelState.Clear();
        ModelState.AddModelError("", "جزئیات سبد یا ارسال نیاز به بازبینی دارد. روش و مبلغ فعلی را دوباره تأیید کنید.");
        return View(nameof(Checkout), await PrepareAsync(input, ct));
    }

    private async Task<ShopCheckoutView> PrepareAsync(ShopCheckoutInput input, CancellationToken ct, bool reviewShipping = false)
    {
        var access = await shopper.ResolveAsync(HttpContext, ct);
        var preview = await checkout.PrepareAsync(access, ct);
        input.Confirmed = false;
        input.Ticket = null;
        ModelState.Remove(nameof(input.Ticket));
        ModelState.Remove(nameof(input.Confirmed));
        if (!preview.CanProceed || preview.Cart is not { RowVersion.Length: 8 } cart ||
            preview.ItemsPayableAmount is not decimal itemsAmount)
            return new(preview, input, [], null);

        var geography = await ShippingLocations.ReadAsync(environment, ct);
        var provinces = geography.Provinces.Select(province => new ShopShippingProvince(province.Name,
            province.Cities.Select(city => new ShopShippingLocation($"{province.Code}:{city.Code}", city.Label)).ToArray())).ToArray();

        var destination = ShippingLocations.Find(geography, input.DestinationKey);
        if (destination is not { } location)
        {
            if (reviewShipping || !string.IsNullOrWhiteSpace(input.DestinationKey))
                ModelState.AddModelError("", "شهر مقصد را از فهرست استان‌ها و شهرهای ایران انتخاب کنید.");
            return new(preview, input, provinces, null);
        }

        var available = await orders.GetShippingQuotesAsync(new(location.Province.Code, location.City.Code), ct);
        var quotes = available.Where(quote => quote.FitsOrder(itemsAmount)).ToArray();
        if (quotes.Length > 0)
        {
            input.Ticket = TicketProtector.Protect(JsonSerializer.Serialize(new ShopCheckoutTicket(access, Guid.NewGuid(),
                cart.RowVersion, cart.Items.Select(i => i.CurrentQuote!).ToArray(), input.DestinationKey, quotes)),
                TimeSpan.FromMinutes(15));
        }
        return new(preview, input, provinces, quotes);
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
