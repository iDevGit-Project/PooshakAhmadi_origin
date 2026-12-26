using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Application.Payments;
using PooshakAhmadi.Infrastructure.Payments;

namespace Gbook.Web.Controllers;

[AllowAnonymous]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PaymentController(ICheckoutPaymentService payments) : Controller
{
    [HttpGet(ZarinPalGateway.CallbackPath)]
    public async Task<IActionResult> Callback(CancellationToken ct)
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
        var authority = Request.Query["Authority"];
        var status = Request.Query["Status"];
        if (!Request.IsHttps || authority.Count != 1 || status.Count != 1 ||
            !ZarinPalGateway.IsAuthority(authority[0]) || status[0] is not ("OK" or "NOK"))
            return BadRequest("اطلاعات بازگشت از درگاه معتبر نیست.");

        PaymentCallbackResult result;
        try
        {
            result = await payments.HandleCallbackAsync(authority[0]!, status[0]!, ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            result = PaymentCallbackResult.Pending;
        }

        if (result == PaymentCallbackResult.Invalid)
            return BadRequest("امکان بررسی این درخواست پرداخت وجود ندارد.");

        TempData["ShopPaymentResult"] = result.ToString();
        return RedirectToAction(nameof(Receipt));
    }

    [HttpGet("/payment/result")]
    public IActionResult Receipt()
    {
        if (TempData["ShopPaymentResult"] is not string value ||
            !Enum.TryParse<PaymentCallbackResult>(value, out var result))
            return RedirectToAction("Index", "Home");

        return View("~/Views/Cart/PaymentResult.cshtml", result);
    }
}
