using Gbook.Application.Interfaces.Services;
using Gbook.Domain.Entities;
using Gbook.Web.Areas.Administrator.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Gbook.Web.Areas.Administrator.Controllers
{
    public class AccountController : AdminBaseController
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ISmsService _smsService;
        private readonly ILogger<AccountController> _logger;
        private readonly Gbook.Domain.Context.ApplicationDbContext _db;

        public AccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            ISmsService smsService,
            ILogger<AccountController> logger,
            Gbook.Domain.Context.ApplicationDbContext db)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _smsService = smsService;
            _logger = logger;
            _db = db;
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
                ModelState.AddModelError(string.Empty, "نام کاربری یا کلمه عبور اشتباه است.");
                return View(model);
            }

            // ۳. بررسی دسترسی (منطق شما حفظ شده)
            // ==========================================
            // Validate Administrative Access
            // ==========================================

            var userRoles = await _userManager.GetRolesAsync(user);

            bool hasAdministrativeAccess =
                userRoles.Contains(Constants.SystemRoles.Developer) ||
                userRoles.Contains(Constants.SystemRoles.SuperAdmin) ||
                userRoles.Contains(Constants.SystemRoles.Admin);

            if (!hasAdministrativeAccess)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "نام کاربری یا کلمه عبور اشتباه است.");

                return View(model);
            }

            // ۴. بررسی کلمه عبور 
            HttpContext.Items[PanelHistoryFilter.LoginUser] = user.Id;
            var result = await _signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);

            // <--- شروع منطق جدید 2FA --->
            // ==========================================
            // Two-Factor Authentication
            // Disabled in the current project phase
            // ==========================================

            if (result.RequiresTwoFactor)
            {
                _logger.LogWarning(
                    "Two-factor authentication is not enabled " +
                    "in the current application phase. UserId: {UserId}",
                    user.Id);

                ModelState.AddModelError(
                    string.Empty,
                    "ورود دومرحله‌ای در نسخه فعلی سامانه فعال نیست. لطفاً با مدیر سیستم تماس بگیرید.");

                return View(model);
            }

            //if (result.RequiresTwoFactor)
            //{
            //    _logger.LogInformation("User requires two-factor authentication.");

            //    var token = await _userManager.GenerateTwoFactorTokenAsync(user, "Phone");

            //    var smsResult = await _smsService.SendOtpSmsAsync(user.PhoneNumber, token);
            //    if (!smsResult)
            //    {
            //        _logger.LogError("Failed to send 2FA SMS to {PhoneNumber}", user.PhoneNumber);
            //        ModelState.AddModelError(string.Empty, "خطا در ارسال کد تایید. لطفا مجددا تلاش کنید.");
            //        return View(model);
            //    }

            //    return RedirectToAction(nameof(LoginWith2fa), new { ReturnUrl = returnUrl, RememberMe = model.RememberMe });
            //}
            // <--- پایان منطق جدید 2FA --->

            if (result.Succeeded)
            {
                _logger.LogInformation("User logged in.");
                HttpContext.Items[PanelHistoryFilter.LoginSucceeded] = true;
                TempData["PanelArrival"] = true;
                return RedirectToLocal(returnUrl);
            }
            if (result.IsLockedOut)
            {
                _logger.LogWarning("User account locked out.");
                ModelState.AddModelError(string.Empty, "نام کاربری یا کلمه عبور اشتباه است.");
                return View(model);
            }
            else
            {
                ModelState.AddModelError(string.Empty, "نام کاربری یا کلمه عبور اشتباه است.");
                return View(model);
            }
        }

        [HttpGet]
        [AllowAnonymous]
#nullable enable annotations
        public IActionResult LoginWith2fa(bool rememberMe, string? returnUrl = null)
#nullable restore annotations
        {
            return NotFound();
        }

        //[AllowAnonymous]
        //[HttpGet]
        //public IActionResult LoginWith2fa(bool rememberMe, string returnUrl = null)
        //{
        //    var model = new LoginWith2faViewModel { RememberMe = rememberMe, ReturnUrl = returnUrl };
        //    return View(model);
        //}

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public IActionResult LoginWith2fa(LoginWith2faViewModel model)
        {
            return NotFound();
        }

        //[HttpPost]
        //[AllowAnonymous]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> LoginWith2fa(LoginWith2faViewModel model)
        //{
        //    if (!ModelState.IsValid)
        //    {
        //        return View(model);
        //    }

        //    var user = await _signInManager.GetTwoFactorAuthenticationUserAsync();
        //    if (user == null)
        //    {
        //        throw new InvalidOperationException($"Unable to load two-factor authentication user.");
        //    }

        //    var authenticatorCode = model.TwoFactorCode.Trim();
        //    var result = await _signInManager.TwoFactorSignInAsync("Phone", authenticatorCode, model.RememberMe, rememberClient: false);

        //    if (result.Succeeded)
        //    {
        //        _logger.LogInformation("User with ID '{UserId}' logged in with 2fa.", user.Id);
        //        return RedirectToLocal(model.ReturnUrl);
        //    }
        //    if (result.IsLockedOut)
        //    {
        //        _logger.LogWarning("User with ID '{UserId}' account locked out.", user.Id);
        //        // میتوانید به یک View مخصوص Lockout هدایت کنید
        //        ModelState.AddModelError(string.Empty, "حساب شما به دلیل وارد کردن کدهای نامعتبر قفل شده است.");
        //        return View(model);
        //    }
        //    else
        //    {
        //        _logger.LogWarning("Invalid authenticator code entered for user with ID '{UserId}'.", user.Id);
        //        ModelState.AddModelError(string.Empty, "کد تایید نامعتبر است.");
        //        return View(model);
        //    }
        //}

        // ==========================================
        // Change Password - GET
        // Current Authenticated User Only
        // ==========================================

        [HttpGet]
        [Authorize(
            Roles =
                Constants.SystemRoles.Developer + "," +
                Constants.SystemRoles.SuperAdmin + "," +
                Constants.SystemRoles.Admin)]
        public async Task<IActionResult> ChangePassword()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return Challenge();
            }

            if (!user.IsActive || !(await _userManager.GetRolesAsync(user)).Any(r =>
                r == Constants.SystemRoles.Developer || r == Constants.SystemRoles.SuperAdmin || r == Constants.SystemRoles.Admin))
            {
                return Forbid();
            }

            return View(new ChangePasswordViewModel());
        }

        // ==========================================
        // Change Password - POST
        // Secure Identity Password Change
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("AdminReauthenticationPolicy")]
        [Authorize(
            Roles =
                Constants.SystemRoles.Developer + "," +
                Constants.SystemRoles.SuperAdmin + "," +
                Constants.SystemRoles.Admin)]
        public async Task<IActionResult> ChangePassword(
            ChangePasswordViewModel model)
        {
            // --------------------------------------
            // 1. Validate submitted data
            // --------------------------------------

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // --------------------------------------
            // 2. Resolve current authenticated user
            // --------------------------------------

            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return Challenge();
            }

            if (!user.IsActive || !(await _userManager.GetRolesAsync(user)).Any(r =>
                r == Constants.SystemRoles.Developer || r == Constants.SystemRoles.SuperAdmin || r == Constants.SystemRoles.Admin))
            {
                return Forbid();
            }

            // --------------------------------------
            // 3. Prevent reusing current password
            // --------------------------------------

            if (string.Equals(
                    model.CurrentPassword,
                    model.NewPassword,
                    StringComparison.Ordinal))
            {
                ModelState.AddModelError(
                    nameof(model.NewPassword),
                    "رمز عبور جدید باید با رمز فعلی متفاوت باشد.");

                return View(model);
            }

            // --------------------------------------
            // 4. Change password using Identity
            // --------------------------------------

            await using var transaction = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var result = await _userManager.ChangePasswordAsync(
                user,
                model.CurrentPassword,
                model.NewPassword);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    switch (error.Code)
                    {
                        case "PasswordMismatch":

                            ModelState.AddModelError(
                                nameof(model.CurrentPassword),
                                "رمز عبور فعلی صحیح نیست.");

                            break;

                        default:

                            ModelState.AddModelError(
                                nameof(model.NewPassword),
                                error.Description);

                            break;
                    }
                }

                _logger.LogWarning(
                    "Password change failed for UserId: {UserId}",
                    user.Id);

                return View(model);
            }

            // --------------------------------------
            // 5. Refresh current authentication session
            // --------------------------------------

            var refreshTokens = await _db.RefreshTokens.Where(t => t.UserId == user.Id && !t.IsRevoked).ToListAsync();
            foreach (var refresh in refreshTokens) refresh.IsRevoked = true;
            user.TwoFactorCode = null;
            user.TwoFactorCodeExpiry = null;
            user.RefreshToken = null;
            user.RefreshTokenExpiryTime = null;
            var clearResult = await _userManager.UpdateAsync(user);
            if (!clearResult.Succeeded)
            {
                ModelState.AddModelError(string.Empty, "تغییر رمز به دلیل خطای ذخیره‌سازی انجام نشد.");
                return View(model);
            }
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
            try
            {
                await _signInManager.RefreshSignInAsync(user);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Password changed; current session refresh failed. UserId: {UserId}", user.Id);
                await _signInManager.SignOutAsync();
                TempData["SuccessMessage"] = "رمز عبور تغییر یافت. لطفاً مجدداً وارد شوید.";
                return RedirectToAction(nameof(Login));
            }

            // --------------------------------------
            // 6. Security audit logging
            // --------------------------------------

            try { _logger.LogInformation("Password changed successfully for UserId: {UserId}", user.Id); }
            catch { /* Password change has already been committed. */ }

            // --------------------------------------
            // 7. Redirect after success
            // --------------------------------------

            TempData["SuccessMessage"] =
                "رمز عبور حساب کاربری شما با موفقیت تغییر یافت.";

            return RedirectToAction(nameof(ChangePassword));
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

    //public class AccountController : AdminBaseController
    //{
    //    private readonly SignInManager<ApplicationUser> _signInManager;
    //    private readonly UserManager<ApplicationUser> _userManager;
    //    private readonly ISmsService _smsService;
    //    private readonly ILogger<AccountController> _logger; // <--- ILogger اضافه شد

    //    public AccountController(
    //        SignInManager<ApplicationUser> signInManager,
    //        UserManager<ApplicationUser> userManager,
    //        ISmsService smsService,
    //        ILogger<AccountController> logger) // <--- ILogger اضافه شد
    //    {
    //        _signInManager = signInManager;
    //        _userManager = userManager;
    //        _smsService = smsService;
    //        _logger = logger; // <--- ILogger اضافه شد
    //    }

    //    [HttpGet]
    //    [AllowAnonymous]
    //    public IActionResult Login(string returnUrl = null)
    //    {
    //        if (User.Identity.IsAuthenticated)
    //        {
    //            // اینجا بهتر است به جای "Admin" از "Dashboard" استفاده کنید اگر چنین کنترلری دارید
    //            return RedirectToAction("Index", "Admin", new { area = "Administrator" });
    //        }

    //        ViewData["ReturnUrl"] = returnUrl;
    //        return View();
    //    }

    //    [HttpPost]
    //    [AllowAnonymous]
    //    [ValidateAntiForgeryToken]
    //    public async Task<IActionResult> Login(LoginViewModel model, string returnUrl = null)
    //    {
    //        returnUrl ??= Url.Content("~/Administrator/Admin/Index");
    //        ViewData["ReturnUrl"] = returnUrl;

    //        if (!ModelState.IsValid)
    //        {
    //            return View(model);
    //        }

    //        // ۱. پیدا کردن کاربر بر اساس شماره موبایل
    //        var user = await _userManager.FindByNameAsync(model.Username);

    //        if (user == null)
    //        {
    //            ModelState.AddModelError(string.Empty, "نام کاربری یا کلمه عبور اشتباه است.");
    //            return View(model);
    //        }

    //        // ۲. بررسی فعال بودن حساب کاربری (منطق شما حفظ شده)
    //        if (!user.IsActive)
    //        {
    //            ModelState.AddModelError(string.Empty, "حساب کاربری شما غیرفعال شده است.");
    //            return View(model);
    //        }

    //        // ۳. بررسی دسترسی (منطق شما حفظ شده)
    //        // ==========================================
    //        // Validate Administrative Access
    //        // ==========================================

    //        var userRoles = await _userManager.GetRolesAsync(user);

    //        bool hasAdministrativeAccess =
    //            userRoles.Contains(Constants.SystemRoles.Developer) ||
    //            userRoles.Contains(Constants.SystemRoles.SuperAdmin) ||
    //            userRoles.Contains(Constants.SystemRoles.Admin);

    //        if (!hasAdministrativeAccess)
    //        {
    //            ModelState.AddModelError(
    //                string.Empty,
    //                "شما مجوز ورود به پنل مدیریت را ندارید.");

    //            return View(model);
    //        }

    //        // ۴. بررسی کلمه عبور 
    //        var result = await _signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);

    //        // <--- شروع منطق جدید 2FA --->
    //        // ==========================================
    //        // Two-Factor Authentication
    //        // Disabled in the current project phase
    //        // ==========================================

    //        if (result.RequiresTwoFactor)
    //        {
    //            _logger.LogWarning(
    //                "Two-factor authentication is not enabled " +
    //                "in the current application phase. UserId: {UserId}",
    //                user.Id);

    //            ModelState.AddModelError(
    //                string.Empty,
    //                "ورود دومرحله‌ای در نسخه فعلی سامانه فعال نیست. لطفاً با مدیر سیستم تماس بگیرید.");

    //            return View(model);
    //        }

    //        // <--- پایان منطق جدید 2FA --->

    //        if (result.Succeeded)
    //        {
    //            _logger.LogInformation("User logged in.");
    //            return RedirectToLocal(returnUrl);
    //        }
    //        if (result.IsLockedOut)
    //        {
    //            _logger.LogWarning("User account locked out.");
    //            ModelState.AddModelError(string.Empty, "به دلیل تلاش‌های ناموفق مکرر، حساب شما موقتاً مسدود شده است.");
    //            return View(model);
    //        }
    //        else
    //        {
    //            ModelState.AddModelError(string.Empty, "نام کاربری یا کلمه عبور اشتباه است.");
    //            return View(model);
    //        }
    //    }

    //    [HttpGet]
    //    [AllowAnonymous]
    //    public IActionResult LoginWith2fa(bool rememberMe, string? returnUrl = null)
    //    {
    //        return NotFound();
    //    }


    //    [HttpPost]
    //    [AllowAnonymous]
    //    [ValidateAntiForgeryToken]
    //    public IActionResult LoginWith2fa(LoginWith2faViewModel model)
    //    {
    //        return NotFound();
    //    }


    //    [HttpGet]
    //    [Authorize(
    //        Roles =
    //            Constants.SystemRoles.Developer + "," +
    //            Constants.SystemRoles.SuperAdmin + "," +
    //            Constants.SystemRoles.Admin)]
    //    public async Task<IActionResult> ChangePassword()
    //    {
    //        var user = await _userManager.GetUserAsync(User);

    //        if (user == null)
    //        {
    //            return Challenge();
    //        }

    //        if (!user.IsActive)
    //        {
    //            return Forbid();
    //        }

    //        return View(new ChangePasswordViewModel());
    //    }

    //    // ==========================================
    //    // Change Password - POST
    //    // Secure Identity Password Change
    //    // ==========================================

    //    [HttpPost]
    //    [ValidateAntiForgeryToken]
    //    [Authorize(
    //        Roles =
    //            Constants.SystemRoles.Developer + "," +
    //            Constants.SystemRoles.SuperAdmin + "," +
    //            Constants.SystemRoles.Admin)]
    //    public async Task<IActionResult> ChangePassword(
    //        ChangePasswordViewModel model)
    //    {
    //        // --------------------------------------
    //        // 1. Validate submitted data
    //        // --------------------------------------

    //        if (!ModelState.IsValid)
    //        {
    //            return View(model);
    //        }

    //        // --------------------------------------
    //        // 2. Resolve current authenticated user
    //        // --------------------------------------

    //        var user = await _userManager.GetUserAsync(User);

    //        if (user == null)
    //        {
    //            return Challenge();
    //        }

    //        if (!user.IsActive)
    //        {
    //            return Forbid();
    //        }

    //        // --------------------------------------
    //        // 3. Prevent reusing current password
    //        // --------------------------------------

    //        if (string.Equals(
    //                model.CurrentPassword,
    //                model.NewPassword,
    //                StringComparison.Ordinal))
    //        {
    //            ModelState.AddModelError(
    //                nameof(model.NewPassword),
    //                "رمز عبور جدید باید با رمز فعلی متفاوت باشد.");

    //            return View(model);
    //        }

    //        // --------------------------------------
    //        // 4. Change password using Identity
    //        // --------------------------------------

    //        var result = await _userManager.ChangePasswordAsync(
    //            user,
    //            model.CurrentPassword,
    //            model.NewPassword);

    //        if (!result.Succeeded)
    //        {
    //            foreach (var error in result.Errors)
    //            {
    //                switch (error.Code)
    //                {
    //                    case "PasswordMismatch":

    //                        ModelState.AddModelError(
    //                            nameof(model.CurrentPassword),
    //                            "رمز عبور فعلی صحیح نیست.");

    //                        break;

    //                    default:

    //                        ModelState.AddModelError(
    //                            nameof(model.NewPassword),
    //                            error.Description);

    //                        break;
    //                }
    //            }

    //            _logger.LogWarning(
    //                "Password change failed for UserId: {UserId}",
    //                user.Id);

    //            return View(model);
    //        }

    //        // --------------------------------------
    //        // 5. Refresh current authentication session
    //        // --------------------------------------

    //        await _signInManager.RefreshSignInAsync(user);

    //        // --------------------------------------
    //        // 6. Security audit logging
    //        // --------------------------------------

    //        _logger.LogInformation(
    //            "Password changed successfully for UserId: {UserId}",
    //            user.Id);

    //        // --------------------------------------
    //        // 7. Redirect after success
    //        // --------------------------------------

    //        TempData["SuccessMessage"] =
    //            "رمز عبور حساب کاربری شما با موفقیت تغییر یافت.";

    //        return RedirectToAction(nameof(ChangePassword));
    //    }

    //    [HttpPost]
    //    [ValidateAntiForgeryToken]
    //    public async Task<IActionResult> Logout()
    //    {
    //        await _signInManager.SignOutAsync();
    //        _logger.LogInformation("User logged out.");
    //        return RedirectToAction(nameof(Login));
    //    }

    //    private IActionResult RedirectToLocal(string returnUrl)
    //    {
    //        if (Url.IsLocalUrl(returnUrl))
    //        {
    //            return Redirect(returnUrl);
    //        }
    //        else
    //        {
    //            // اینجا هم بهتر است به یک داشبورد مرکزی هدایت شود
    //            return RedirectToAction("Index", "Admin", new { area = "Administrator" });
    //        }
    //    }

    //    [AllowAnonymous]
    //    [HttpGet("ForgotPassword")]
    //    public IActionResult ForgotPassword()
    //    {
    //        return View();
    //    }

    //    [HttpGet]
    //    [AllowAnonymous]
    //    public IActionResult AccessDenied()
    //    {
    //        return View();
    //    }
    //}
}
