using Gbook.Domain.Context;
using Gbook.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace Gbook.Web.Areas.Administrator.Controllers;

// Self-service operations never accept an account identifier or expose the role-management tabs.
[Authorize(Roles = "Developer,SuperAdmin,Admin")]
public sealed class PanelProfileController(UserManager<ApplicationUser> users, ApplicationDbContext db,
    ILogger<PanelProfileController> logger, IActionDescriptorCollectionProvider actions) : AdminBaseController
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(User);
        if (user == null || !user.IsActive) return Forbid();
        var rules = PanelPermissions.Navigation(actions)
            .Where(x => x.Key.StartsWith("PanelProfile.") || x.Key == "Account.ChangePassword").ToArray();
        if ((await PanelPermissionFilter.AllowedAsync(db, User, user.Id, rules, cancellationToken)).Count == 0)
            return Forbid();
        return View(user);
    }

    private IActionResult TabResult(string message, bool ok = false, string tab = "kt_tab_settings")
    {
        TempData[ok ? "SuccessMessage" : "ErrorMessage"] = message;
        if (User.IsInRole("Developer") && Request.Form.ContainsKey("fromRole"))
            return RedirectToAction("Index", "Role", null, tab);
        return RedirectToAction(nameof(Index));
    }

    [System.ComponentModel.DisplayName("تنظیم اعلان‌های شخصی")]
    [HttpPost("~/Administrator/Role/SaveNotifications"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveNotifications([FromForm] bool? enabled)
    {
        if ((await users.GetUserAsync(User))?.IsActive != true) return Forbid();
        if (!ModelState.IsValid || !enabled.HasValue) return BadRequest();
        var user = await users.GetUserAsync(User);
        var marker = new Claim(ApplicationRole.MutePanelNotices, "1");
        var muted = (await users.GetClaimsAsync(user)).Any(c => c.Type == marker.Type && c.Value == marker.Value);
        if (muted == enabled.Value)
        {
            var result = muted ? await users.RemoveClaimAsync(user, marker)
                               : await users.AddClaimAsync(user, marker);
            if (!result.Succeeded) return TabResult("تنظیم اعلان‌ها ذخیره نشد. صفحه را تازه کنید.");
        }
        return TabResult(enabled.Value ? "اعلان‌های ورود فعال شد." : "اعلان‌های ورود خاموش شد.", true);
    }

    [System.ComponentModel.DisplayName("ویرایش اطلاعات کاربری شخصی")]
    [HttpPost("~/Administrator/Role/SaveProfile"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveProfile([FromForm] string firstName, [FromForm] string lastName,
        [FromForm] string email, [FromForm] string currentPassword,
        [FromServices] SignInManager<ApplicationUser> signIn)
    {
        const string tab = "kt_tab_user_info";
        if ((await users.GetUserAsync(User))?.IsActive != true) return Forbid();
        var user = await users.GetUserAsync(User);
        firstName = firstName?.Trim();
        lastName = lastName?.Trim();
        email = email?.Trim();
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName) ||
            firstName.Length > 100 || lastName.Length > 100 ||
            (email != null && (email.Length > 256 || !new EmailAddressAttribute().IsValid(email))))
            return TabResult("نام، نام خانوادگی و نشانی ایمیل را بررسی کنید.", tab: tab);

        bool changeEmail = !string.Equals(email ?? "", user.Email ?? "", StringComparison.OrdinalIgnoreCase);
        if (changeEmail)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(currentPassword) ||
                !(await signIn.CheckPasswordSignInAsync(user, currentPassword, lockoutOnFailure: true)).Succeeded)
                return TabResult("تغییر ایمیل به نشانی معتبر و تأیید گذرواژهٔ فعلی نیاز دارد.", tab: tab);
            var normalized = users.NormalizeEmail(email);
            if (await db.Users.AnyAsync(u => u.Id != user.Id && u.NormalizedEmail == normalized))
                return TabResult("این نشانی ایمیل قابل استفاده نیست.", tab: tab);
        }
        user.FirstName = firstName;
        user.LastName = lastName;
        var saved = changeEmail ? await users.SetEmailAsync(user, email) : await users.UpdateAsync(user);
        if (!saved.Succeeded) return TabResult("ذخیرهٔ پروفایل انجام نشد. صفحه را تازه کنید.", tab: tab);
        await signIn.RefreshSignInAsync(user);
        return TabResult("اطلاعات کاربری ذخیره شد.", true, tab);
    }

    [System.ComponentModel.DisplayName("تغییر تصویر حساب شخصی")]
    [HttpPost("~/Administrator/Role/UploadProfileImage")]
    [Microsoft.AspNetCore.Mvc.RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> UploadProfileImage(IFormFile profileImage)
    {
        if ((await users.GetUserAsync(User))?.IsActive != true) return Forbid();
        // Legacy AJAX may not send a token. Accept only a verified exact-origin browser POST in that case.
        var antiforgery = HttpContext.RequestServices.GetRequiredService<Microsoft.AspNetCore.Antiforgery.IAntiforgery>();
        if (Request.Headers.ContainsKey("RequestVerificationToken") ||
            (Request.HasFormContentType && (await Request.ReadFormAsync()).ContainsKey("__RequestVerificationToken")))
        {
            if (!await antiforgery.IsRequestValidAsync(HttpContext)) return BadRequest();
        }
        else if (!IsSameOriginUpload()) return BadRequest();

        if (profileImage == null || profileImage.Length < 12 || profileImage.Length > 5 * 1024 * 1024)
            return Json(new { success = false, message = "یک تصویر معتبر با حجم حداکثر ۵ مگابایت انتخاب کنید." });

        var user = await users.GetUserAsync(User);
        if (user == null || !user.IsActive) return Forbid();
#nullable enable annotations
        string? filePath = null;
#nullable restore annotations
        bool saved = false;
        bool created = false;
        try
        {
            await using var input = profileImage.OpenReadStream();
            var header = new byte[12];
            var offset = 0;
            while (offset < header.Length)
            {
                var count = await input.ReadAsync(header.AsMemory(offset, header.Length - offset));
                if (count == 0) break;
                offset += count;
            }
            var extension = Path.GetExtension(profileImage.FileName).ToLowerInvariant();
            bool png = header.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            bool jpeg = header[0] == 255 && header[1] == 216 && header[2] == 255;
            bool webp = header.AsSpan(0, 4).SequenceEqual(new byte[] { 82, 73, 70, 70 }) &&
                header.AsSpan(8, 4).SequenceEqual(new byte[] { 87, 69, 66, 80 });
            if (offset != 12 || !((png && extension == ".png") || (jpeg && (extension == ".jpg" || extension == ".jpeg")) || (webp && extension == ".webp")))
                return Json(new { success = false, message = "فقط تصویر معتبر PNG، JPG یا WebP مجاز است." });

            var environment = HttpContext.RequestServices.GetRequiredService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>();
            var directory = Path.Combine(environment.WebRootPath, "assets", "media", "avatars");
            Directory.CreateDirectory(directory);
            var fileName = Guid.NewGuid().ToString("N") + (jpeg ? ".jpg" : extension);
            filePath = Path.Combine(directory, fileName);
            await using (var stream = new FileStream(filePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                created = true;
                await stream.WriteAsync(header.AsMemory());
                await input.CopyToAsync(stream);
                if (stream.Length != profileImage.Length || stream.Length > 5 * 1024 * 1024)
                    throw new IOException("Invalid image length.");
            }
            var dbPath = $"/assets/media/avatars/{fileName}";
            user.ProfileImage = dbPath;
            var result = await users.UpdateAsync(user);
            if (!result.Succeeded)
                return Json(new { success = false, message = "ذخیره مسیر تصویر انجام نشد." });
            saved = true;
            return Json(new { success = true, message = "تصویر پروفایل بروزرسانی شد.", imagePath = dbPath });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Profile image upload failed. UserId: {UserId}", user.Id);
            return Json(new { success = false, message = "ذخیره تصویر با خطا مواجه شد." });
        }
        finally
        {
            if (!saved && created && filePath != null)
            {
                try { System.IO.File.Delete(filePath); } catch { }
            }
        }
    }

    private bool IsSameOriginUpload()
    {
        var fetchSite = Request.Headers["Sec-Fetch-Site"].ToString();
        if (!string.IsNullOrEmpty(fetchSite) && !string.Equals(fetchSite, "same-origin", StringComparison.Ordinal)) return false;
        var source = Request.Headers["Origin"].ToString();
        if (string.IsNullOrWhiteSpace(source)) source = Request.Headers["Referer"].ToString();
        if (!Uri.TryCreate(source, UriKind.Absolute, out var origin) || !Uri.TryCreate($"{Request.Scheme}://{Request.Host}", UriKind.Absolute, out var expected)) return false;
        return string.Equals(origin.Scheme, expected.Scheme, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(origin.IdnHost, expected.IdnHost, StringComparison.OrdinalIgnoreCase) && origin.Port == expected.Port;
    }
}
