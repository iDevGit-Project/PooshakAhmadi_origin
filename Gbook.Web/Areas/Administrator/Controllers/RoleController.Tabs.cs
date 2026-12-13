using Gbook.Domain.Entities;
using Gbook.Web.Areas.Administrator.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace Gbook.Web.Areas.Administrator.Controllers;

public partial class RoleController
{
    private async Task<RoleManagementPageViewModel> LoadRoleTabs(ApplicationUser user,
        List<RoleViewModel> roles, int loginPage, int operationPage)
    {
        foreach (var role in roles.Where(r => r.IsSystem)) role.IsSuspended = false;
        var logins = PanelHistory.Read(HttpContext.RequestServices, true, loginPage);
        var operations = PanelHistory.Read(HttpContext.RequestServices, false, operationPage);
        var ids = logins.Rows.Concat(operations.Rows).Select(x => x.Actor).Where(x => x > 0).Distinct().ToArray();
        if (ids.Length > 0)
            logins.Users = operations.Users = await _db.Users.AsNoTracking()
                .Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.UserName);

        var image = user.ProfileImage?.Trim().Replace('\\','/').TrimStart('~','/');
        var host = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>();
        var avatar = !string.IsNullOrEmpty(image) && image.StartsWith("assets/media/avatars/", StringComparison.OrdinalIgnoreCase)
            && !image.Contains("..") && image.IndexOfAny(new[]{'\'', '"', ':', '(', ')'}) < 0 &&
            host.WebRootFileProvider.GetFileInfo(image).Exists ? "/" + image : "/Admin/assets/media/avatars/account.png";

        return new RoleManagementPageViewModel
        {
            Roles = roles, UserProfile = new() { CurrentProfileImagePath = avatar },
            FirstName = user.FirstName, LastName = user.LastName, Email = user.Email,
            Username = user.UserName, EmailVerified = user.EmailConfirmed, IsActive = user.IsActive,
            Memberships = (await _userManager.GetRolesAsync(user)).OrderBy(n => n).ToArray(),
            HasPassword = await _userManager.HasPasswordAsync(user),
            Notifications = !(await _userManager.GetClaimsAsync(user))
                .Any(c => c.Type == ApplicationRole.MutePanelNotices && c.Value == "1"),
            Logins = logins, Operations = operations
        };
    }

    private IActionResult TabResult(string message, bool ok = false, string tab = "kt_tab_settings")
    {
        TempData[ok ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Index), controllerName: "Role", routeValues: null, fragment: tab);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveNotifications([FromForm] bool? enabled)
    {
        if (!await IsCurrentDeveloperAsync()) return Forbid();
        if (!ModelState.IsValid || !enabled.HasValue) return BadRequest();
        var user = await _userManager.GetUserAsync(User);
        var marker = new Claim(ApplicationRole.MutePanelNotices, "1");
        var muted = (await _userManager.GetClaimsAsync(user)).Any(c => c.Type == marker.Type && c.Value == marker.Value);
        if (muted == enabled.Value)
        {
            var result = muted ? await _userManager.RemoveClaimAsync(user, marker)
                               : await _userManager.AddClaimAsync(user, marker);
            if (!result.Succeeded) return TabResult("تنظیم اعلان‌ها ذخیره نشد. صفحه را تازه کنید.");
        }
        return TabResult(enabled.Value ? "اعلان‌های ورود فعال شد." : "اعلان‌های ورود خاموش شد.", true);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveProfile([FromForm] string firstName, [FromForm] string lastName,
        [FromForm] string email, [FromForm] string currentPassword,
        [FromServices] SignInManager<ApplicationUser> signIn)
    {
        const string tab = "kt_tab_user_info";
        if (!await IsCurrentDeveloperAsync()) return Forbid();
        var user = await _userManager.GetUserAsync(User);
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
            var normalized = _userManager.NormalizeEmail(email);
            if (await _db.Users.AnyAsync(u => u.Id != user.Id && u.NormalizedEmail == normalized))
                return TabResult("این نشانی ایمیل قابل استفاده نیست.", tab: tab);
        }
        user.FirstName = firstName;
        user.LastName = lastName;
        var saved = changeEmail ? await _userManager.SetEmailAsync(user, email) : await _userManager.UpdateAsync(user);
        if (!saved.Succeeded) return TabResult("ذخیرهٔ پروفایل انجام نشد. صفحه را تازه کنید.", tab: tab);
        await signIn.RefreshSignInAsync(user);
        return TabResult("اطلاعات کاربری ذخیره شد.", true, tab);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetRoleStatus([FromForm] int roleId, [FromForm] string operation,
        [FromForm] bool confirmed)
    {
        if (!await IsCurrentDeveloperAsync()) return Forbid();
        if (!ModelState.IsValid || roleId <= 0 || !confirmed || operation is not ("suspend" or "resume"))
            return TabResult("نقش و عملیات مورد نظر را انتخاب و تأیید کنید.");

        await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var role = await _roleManager.FindByIdAsync(roleId.ToString());
        if (role == null) return TabResult("نقش انتخاب‌شده دیگر وجود ندارد.");
        if (ApplicationRole.IsSystem(role.Name) || ApplicationRole.IsSystem(role.NormalizedName)) return Forbid();
        var claims = await _roleManager.GetClaimsAsync(role);
        bool suspend = operation == "suspend";
        if (ApplicationRole.IsSuspended(role.Name, claims) == suspend)
            return TabResult("وضعیت نقش تغییر کرده است. فهرست را دوباره بررسی کنید.");

        var flag = new Claim(ApplicationRole.Suspension, "1");
        var result = suspend ? await _roleManager.AddClaimAsync(role, flag)
                             : await _roleManager.RemoveClaimAsync(role, flag);
        if (!result.Succeeded) return TabResult("تغییر وضعیت نقش انجام نشد.");
        await tx.CommitAsync();
        AuditRole(suspend ? "Suspended" : "Resumed", role.Id);
        HttpContext.Items[PanelHistoryFilter.RoleTarget] = (suspend ? "تعلیق نقش " : "فعال‌سازی نقش ") + role.Id;
        return TabResult(suspend ? "نقش بدون حذف اعضا یا مجوزها تعلیق شد." : "نقش دوباره فعال شد.", true);
    }
}
