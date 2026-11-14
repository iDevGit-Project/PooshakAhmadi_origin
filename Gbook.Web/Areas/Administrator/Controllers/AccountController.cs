using Gbook.Application.Interfaces.Services;
using Gbook.Domain.Entities;
using Gbook.Web.Areas.Administrator.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Gbook.Web.Areas.Administrator.Controllers
{
    public class AccountController : AdminBaseController
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ISmsService _smsService;
        private readonly ILogger<AccountController> _logger; // <--- ILogger اضافه شد

        public AccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            ISmsService smsService,
            ILogger<AccountController> logger) // <--- ILogger اضافه شد
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _smsService = smsService;
            _logger = logger; // <--- ILogger اضافه شد
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string returnUrl = null)
        {
            if (User.Identity.IsAuthenticated)
            {
                // اینجا بهتر است به جای "Admin" از "Dashboard" استفاده کنید اگر چنین کنترلری دارید
                return RedirectToAction("Index", "Admin", new { area = "Administrator" });
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string returnUrl = null)
        {
            returnUrl ??= Url.Content("~/Administrator/Admin/Index");
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // ۱. پیدا کردن کاربر بر اساس شماره موبایل
            var user = await _userManager.FindByNameAsync(model.Username);

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "نام کاربری یا کلمه عبور اشتباه است.");
                return View(model);
            }

            // ۲. بررسی فعال بودن حساب کاربری (منطق شما حفظ شده)
            if (!user.IsActive)
            {
                ModelState.AddModelError(string.Empty, "حساب کاربری شما غیرفعال شده است.");
                return View(model);
            }

            // ۳. بررسی دسترسی (منطق شما حفظ شده)
            var userRoles = await _userManager.GetRolesAsync(user);
            if (!userRoles.Contains("Admin") && !userRoles.Contains("Developer"))
            {
                ModelState.AddModelError(string.Empty, "شما مجوز ورود به پنل مدیریت را ندارید.");
                return View(model);
            }

            // ۴. بررسی کلمه عبور 
            var result = await _signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);

            // <--- شروع منطق جدید 2FA --->
            if (result.RequiresTwoFactor)
            {
                _logger.LogInformation("User requires two-factor authentication.");

                var token = await _userManager.GenerateTwoFactorTokenAsync(user, "Phone");

                var smsResult = await _smsService.SendOtpSmsAsync(user.PhoneNumber, token);
                if (!smsResult)
                {
                    _logger.LogError("Failed to send 2FA SMS to {PhoneNumber}", user.PhoneNumber);
                    ModelState.AddModelError(string.Empty, "خطا در ارسال کد تایید. لطفا مجددا تلاش کنید.");
                    return View(model);
                }

                return RedirectToAction(nameof(LoginWith2fa), new { ReturnUrl = returnUrl, RememberMe = model.RememberMe });
            }
            // <--- پایان منطق جدید 2FA --->

            if (result.Succeeded)
            {
                _logger.LogInformation("User logged in.");
                return RedirectToLocal(returnUrl);
            }
            if (result.IsLockedOut)
            {
                _logger.LogWarning("User account locked out.");
                ModelState.AddModelError(string.Empty, "به دلیل تلاش‌های ناموفق مکرر، حساب شما موقتاً مسدود شده است.");
                return View(model);
            }
            else
            {
                ModelState.AddModelError(string.Empty, "نام کاربری یا کلمه عبور اشتباه است.");
                return View(model);
            }
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult LoginWith2fa(bool rememberMe, string returnUrl = null)
        {
            var model = new LoginWith2faViewModel { RememberMe = rememberMe, ReturnUrl = returnUrl };
            return View(model);
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LoginWith2fa(LoginWith2faViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _signInManager.GetTwoFactorAuthenticationUserAsync();
            if (user == null)
            {
                throw new InvalidOperationException($"Unable to load two-factor authentication user.");
            }

            var authenticatorCode = model.TwoFactorCode.Trim();
            var result = await _signInManager.TwoFactorSignInAsync("Phone", authenticatorCode, model.RememberMe, rememberClient: false);

            if (result.Succeeded)
            {
                _logger.LogInformation("User with ID '{UserId}' logged in with 2fa.", user.Id);
                return RedirectToLocal(model.ReturnUrl);
            }
            if (result.IsLockedOut)
            {
                _logger.LogWarning("User with ID '{UserId}' account locked out.", user.Id);
                // میتوانید به یک View مخصوص Lockout هدایت کنید
                ModelState.AddModelError(string.Empty, "حساب شما به دلیل وارد کردن کدهای نامعتبر قفل شده است.");
                return View(model);
            }
            else
            {
                _logger.LogWarning("Invalid authenticator code entered for user with ID '{UserId}'.", user.Id);
                ModelState.AddModelError(string.Empty, "کد تایید نامعتبر است.");
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            _logger.LogInformation("User logged out.");
            return RedirectToAction(nameof(Login));
        }

        private IActionResult RedirectToLocal(string returnUrl)
        {
            if (Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            else
            {
                // اینجا هم بهتر است به یک داشبورد مرکزی هدایت شود
                return RedirectToAction("Index", "Admin", new { area = "Administrator" });
            }
        }

        [AllowAnonymous]
        [HttpGet("ForgotPassword")]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
