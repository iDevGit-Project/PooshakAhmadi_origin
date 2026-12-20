using System.Text.RegularExpressions;
using Gbook.Application.DTOs.Auth;
using Gbook.Application.Interfaces.Services;
using Gbook.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Gbook.Web.Controllers;

[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ShopAccountController(IAuthService authentication, UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn) : Controller
{
    [HttpGet]
    public IActionResult Login() => View();

    [HttpPost, EnableRateLimiting("OtpPolicy")]
    public async Task<IActionResult> Send(string mobile)
    {
        if (mobile == null || !Regex.IsMatch(mobile, @"\A09[0-9]{9}\z")) return BadRequest();
        var result = await authentication.SendOtpAsync(new SendOtpDto { Mobile = mobile });
        if (!result.IsSuccess)
        {
            ModelState.AddModelError("", "ارسال کد انجام نشد. شماره را بررسی و کمی بعد تلاش کنید.");
            return View(nameof(Login));
        }
        return View(nameof(Login), mobile);
    }

    [HttpPost, EnableRateLimiting("OtpPolicy")]
    public async Task<IActionResult> Verify(string mobile, string code)
    {
        if (mobile == null || code == null || !Regex.IsMatch(mobile, @"\A09[0-9]{9}\z") ||
            !Regex.IsMatch(code, @"\A[0-9]{6}\z")) return BadRequest();

        var result = await authentication.VerifyOtpAsync(new VerifyOtpDto { Mobile = mobile, Code = code });
        var user = result.IsSuccess ? await users.FindByNameAsync(mobile) : null;
        if (user is not { IsActive: true })
        {
            ModelState.AddModelError("", "کد تأیید معتبر نیست یا ورود ممکن نشد.");
            return View(nameof(Login), mobile);
        }

        await signIn.SignInAsync(user, isPersistent: false);
        return RedirectToAction("Index", "Cart");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction("Index", "Catalog");
    }
}
