using Gbook.Domain.Entities;
using Gbook.Infrastructure.DbTools;
using Gbook.Web.Areas.Administrator.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Gbook.Web.Areas.Administrator.Controllers
{
    [Area("Administrator")]
    [Authorize(Roles = Constants.SystemRoles.Developer)]
    public class RoleController : AdminBaseController
    {
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly Gbook.Domain.Context.ApplicationDbContext _db;
        private readonly Microsoft.Extensions.Logging.ILogger<RoleController> _logger;

        public RoleController(RoleManager<ApplicationRole> roleManager, UserManager<ApplicationUser> userManager,
            Gbook.Domain.Context.ApplicationDbContext db,
            Microsoft.Extensions.Logging.ILogger<RoleController> logger)
        {
            _roleManager = roleManager;
            _userManager = userManager;
            _db = db;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (!await IsCurrentDeveloperAsync()) return Forbid();
            ViewBag.TotalUsers = await _userManager.Users.CountAsync(u => u.IsActive);

            var query = _roleManager.Roles.AsQueryable();

            var roles = await query
                .Select(r => new RoleViewModel
                {
                    Id = r.Id.ToString(),
                    Name = r.Name,
                    DisplayName = r.DisplayName
                })
                .ToListAsync();

            // --- تغییر اصلی اینجاست ---
            // دریافت کاربر فعلی از دیتابیس برای خواندن آخرین وضعیت عکس پروفایل
            var user = await _userManager.GetUserAsync(User);

            // اگر کاربر لاگین بود و عکس داشت مسیر آن، در غیر این صورت عکس پیش‌فرض
            var profileImagePath = user?.ProfileImage ?? "/assets/media/avatars/300-1.jpg";

            // مقداردهی مدل ترکیبی
            var viewModel = new RoleManagementPageViewModel
            {
                Roles = roles,
                UserProfile = new UserProfileViewModel
                {
                    CurrentProfileImagePath = profileImagePath
                }
            };

            return View(viewModel);
        }

        [HttpGet]
        public IActionResult Create()
        {
            // The Administrator cookie has been validated and refreshed before role authorization.
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RoleViewModel model)
        {
            if (!await IsCurrentDeveloperAsync()) return Forbid();
            // The existing Create view posts RoleViewModel; Id is not an input for creation.
            ModelState.Remove(nameof(RoleViewModel.Id));
            if (model == null || string.IsNullOrWhiteSpace(model.Name) || string.IsNullOrWhiteSpace(model.DisplayName))
            {
                TempData["ErrorMessage"] = "نام سیستمی و عنوان نقش الزامی است.";
                return RedirectToAction(nameof(Index));
            }
            model.Name = model.Name.Trim();
            model.DisplayName = model.DisplayName.Trim();
            if (model.Name.Length > 256 || model.DisplayName.Length > 100 || model.Name.Any(char.IsWhiteSpace))
            {
                TempData["ErrorMessage"] = "نام سیستمی بدون فاصله و عنوان نقش حداکثر ۱۰۰ کاراکتر باشد.";
                return RedirectToAction(nameof(Index));
            }
            if (ModelState.IsValid)
            {
                if (model.Name.Equals(Constants.SystemRoles.Developer, StringComparison.OrdinalIgnoreCase) && !User.IsInRole(Constants.SystemRoles.Developer))
                {
                    TempData["ErrorMessage"] = "شما مجاز به ایجاد نقش توسعه‌دهنده نیستید.";
                    return RedirectToAction(nameof(Index));
                }

                var roleExists = await _roleManager.RoleExistsAsync(model.Name);
                if (!roleExists)
                {
                    var role = new ApplicationRole
                    {
                        Name = model.Name,
                        DisplayName = model.DisplayName
                    };

                    var result = await _roleManager.CreateAsync(role);
                    if (result.Succeeded)
                    {
                        AuditRole("Created", role.Id);
                        TempData["SuccessMessage"] = $"نقش '{model.DisplayName}' با موفقیت ساخته شد.";
                        return RedirectToAction(nameof(Index));
                    }

                    TempData["ErrorMessage"] = string.Join(" | ", result.Errors.Select(e => e.Description));
                }
                else
                {
                    TempData["ErrorMessage"] = "این نام سیستمی تکراری است.";
                }
            }
            if (!ModelState.IsValid) TempData["ErrorMessage"] = "اطلاعات نقش نامعتبر است.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            if (!await IsCurrentDeveloperAsync()) return Forbid();
            if (!int.TryParse(id, out var parsedId) || parsedId <= 0)
                return NotFound();

            var role = await _roleManager.FindByIdAsync(id);
            if (role == null)
                return NotFound();

            if (role.Name == Constants.SystemRoles.Developer && !User.IsInRole(Constants.SystemRoles.Developer))
            {
                TempData["ErrorMessage"] = "شما اجازه ویرایش مشخصات نقش توسعه‌دهنده را ندارید.";
                return RedirectToAction(nameof(Index));
            }

            var model = new EditRoleViewModel
            {
                Id = role.Id.ToString(),
                Name = role.Name,
                DisplayName = role.DisplayName
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditRoleViewModel model)
        {
            if (!await IsCurrentDeveloperAsync()) return Forbid();
            if (model == null || !int.TryParse(model.Id, out var roleId) || roleId <= 0) return NotFound();
            ModelState.Remove(nameof(EditRoleViewModel.Name));
            var originalRole = await _roleManager.FindByIdAsync(model.Id);
            if (originalRole == null) return NotFound();
            model.Name = originalRole.Name;
            model.DisplayName = model.DisplayName?.Trim();
            if (string.IsNullOrWhiteSpace(model.DisplayName) || model.DisplayName.Length > 100)
                ModelState.AddModelError(nameof(EditRoleViewModel.DisplayName), "عنوان نقش الزامی و حداکثر ۱۰۰ کاراکتر است.");
            if (ModelState.IsValid)
            {
                var role = originalRole;
                if (role == null)
                    return NotFound();

                if (role.Name == Constants.SystemRoles.Developer && !User.IsInRole(Constants.SystemRoles.Developer))
                {
                    TempData["ErrorMessage"] = "شما اجازه ویرایش مشخصات نقش توسعه‌دهنده را ندارید.";
                    return RedirectToAction(nameof(Index));
                }

                // 🟢 فقط نام نمایشی (فارسی) آپدیت می‌شود
                // خطوط مربوط به بررسی تکراری بودن و تغییر Name حذف شدند زیرا Name غیرقابل تغییر است
                role.DisplayName = model.DisplayName;

                var result = await _roleManager.UpdateAsync(role);

                if (result.Succeeded)
                {
                    AuditRole("Edited", role.Id);
                    TempData["SuccessMessage"] = "نقش با موفقیت ویرایش شد.";
                    return RedirectToAction(nameof(Index));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View(model);
        }

        //اصلاح دوم — جلوگیری از حذف نقش‌های اصلی سیستم
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            if (!await IsCurrentDeveloperAsync()) return Forbid();
            if (!int.TryParse(id, out var roleId) || roleId <= 0)
                return NotFound();

            await using var transaction = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var role = await _roleManager.FindByIdAsync(id);

            if (role == null)
                return NotFound();

            // ==========================================
            // Protect core system roles
            // ==========================================

            var protectedRoles = new[]
                    {
                Constants.SystemRoles.Developer,
                Constants.SystemRoles.SuperAdmin,
                Constants.SystemRoles.Admin,
                Constants.SystemRoles.Buyer,
                Constants.SystemRoles.User
            };

            if (protectedRoles.Contains(
                    role.Name,
                    StringComparer.OrdinalIgnoreCase))
            {
                TempData["ErrorMessage"] =
                    "نقش‌های اصلی سیستم قابل حذف نیستند.";

                return RedirectToAction(nameof(Index));
            }

            // ==========================================
            // Prevent deletion of roles assigned to users
            // ==========================================

            var usersInRole = await _userManager
                .GetUsersInRoleAsync(role.Name!);

            if (usersInRole.Count > 0)
            {
                TempData["ErrorMessage"] =
                    "این نقش به کاربران اختصاص داده شده و قابل حذف نیست.";

                return RedirectToAction(nameof(Index));
            }

            // ==========================================
            // Delete custom role
            // ==========================================

            var result = await _roleManager.DeleteAsync(role);

            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] = string.Join(
                    " | ",
                    result.Errors.Select(e => e.Description));

                return RedirectToAction(nameof(Index));
            }

            await transaction.CommitAsync();
            AuditRole("Deleted", role.Id);
            TempData["SuccessMessage"] =
                "نقش سفارشی با موفقیت حذف شد.";

            return RedirectToAction(nameof(Index));
        }

        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Delete(string id)
        //{
        //    if (string.IsNullOrEmpty(id))
        //        return NotFound();

        //    var role = await _roleManager.FindByIdAsync(id);
        //    if (role == null)
        //        return NotFound();

        //    if (role.Name == Constants.SystemRoles.Developer && !User.IsInRole(Constants.SystemRoles.Developer))
        //    {
        //        TempData["ErrorMessage"] = "شما اجازه حذف نقش توسعه‌دهنده را ندارید.";
        //        return RedirectToAction(nameof(Index));
        //    }

        //    var result = await _roleManager.DeleteAsync(role);

        //    if (result.Succeeded)
        //    {
        //        TempData["SuccessMessage"] = "نقش با موفقیت حذف شد.";
        //    }
        //    else
        //    {
        //        TempData["ErrorMessage"] = "خطایی در حذف نقش رخ داد.";
        //    }

        //    return RedirectToAction(nameof(Index));
        //}

        [HttpPost]
        [Microsoft.AspNetCore.Mvc.RequestSizeLimit(6 * 1024 * 1024)]
        public async Task<IActionResult> UploadProfileImage(IFormFile profileImage)
        {
            if (!await IsCurrentDeveloperAsync()) return Forbid();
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

            var user = await _userManager.GetUserAsync(User);
            if (user == null || !user.IsActive) return Forbid();
            string? filePath = null;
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
                var result = await _userManager.UpdateAsync(user);
                if (!result.Succeeded)
                    return Json(new { success = false, message = "ذخیره مسیر تصویر انجام نشد." });
                saved = true;
                return Json(new { success = true, message = "تصویر پروفایل بروزرسانی شد.", imagePath = dbPath });
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Profile image upload failed. UserId: {UserId}", user.Id);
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

        // ==========================================
        // Manage Permissions - GET
        // Developer Only
        // ==========================================

        [HttpGet]
        [Authorize(Roles = Constants.SystemRoles.Developer)]
        public async Task<IActionResult> ManagePermissions(string id)
        {
            if (!await IsCurrentDeveloperAsync()) return Forbid();
            // ======================================
            // 1. Validate Role ID
            // ======================================

            if (!int.TryParse(id, out var parsedId) || parsedId <= 0)
                return NotFound();

            // ======================================
            // 2. Find Target Role
            // ======================================

            var role = await _roleManager.FindByIdAsync(id);

            if (role == null)
                return NotFound();

            // ======================================
            // 3. Identify Protected Developer Role
            // ======================================

            bool isDeveloperRole = string.Equals(
                role.Name,
                Constants.SystemRoles.Developer,
                StringComparison.OrdinalIgnoreCase);

            // ======================================
            // 4. Load Allowed Permissions
            // ======================================

            // Developer:
            // All permissions are visible.
            //
            // Other roles:
            // DeveloperOnly permissions are excluded.

            var availablePermissions =
                Permissions.GenerateAllPermissions(
                    isDeveloper: isDeveloperRole);

            // ======================================
            // 5. Load Existing Role Claims
            // ======================================

            var existingClaims =
                await _roleManager.GetClaimsAsync(role);

            var existingPermissions = existingClaims
                .Where(x => x.Type == "Permission")
                .Select(x => x.Value)
                .ToHashSet(StringComparer.Ordinal);

            // ======================================
            // 6. Prepare ViewModel
            // ======================================

            var model = new ManagePermissionsViewModel
            {
                RoleId = role.Id.ToString(),

                RoleName = role.Name,

                RoleDisplayName = role.DisplayName,

                RoleClaims = new List<RoleClaimViewModel>()
            };

            // ======================================
            // 7. Build Permission List
            // ======================================

            foreach (var permission in availablePermissions)
            {
                model.RoleClaims.Add(
                    new RoleClaimViewModel
                    {
                        Type = "Permission",

                        Value = permission.PolicyName,

                        DisplayName = permission.DisplayName,

                        GroupName = permission.GroupName,

                        Selected = isDeveloperRole || existingPermissions.Contains(permission.PolicyName)
                    });
            }

            // ======================================
            // 8. Return View
            // ======================================

            // Developer permissions are displayed
            // for inspection only.
            //
            // POST operations are blocked for
            // the protected Developer role.

            return View(model);
        }

        // ==========================================
        // Manage Permissions - POST
        // Secure Permission Assignment
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Constants.SystemRoles.Developer)]
        public async Task<IActionResult> ManagePermissions(ManagePermissionsViewModel model)
        {
            if (!await IsCurrentDeveloperAsync()) return Forbid();
            if (model == null || !int.TryParse(model.RoleId, out var roleId) || roleId <= 0)
                return BadRequest();

            var allowed = Permissions.GenerateAllPermissions(isDeveloper: false)
                .Select(p => p.PolicyName).ToHashSet(StringComparer.Ordinal);
            // The existing view posts Type and Value for every row, including unchecked rows.
            // Distinguish an intentionally empty selection from an incomplete submission.
            var submitted = model.RoleClaims;
            if (submitted == null || submitted.Count != allowed.Count ||
                ModelState.Any(x => x.Key.StartsWith("RoleClaims", StringComparison.OrdinalIgnoreCase) && x.Value.Errors.Count != 0))
                return PermissionFormError();

            if (!Request.HasFormContentType) return PermissionFormError();
            var form = await Request.ReadFormAsync();
            for (var i = 0; i < submitted.Count; i++)
                if (!form.ContainsKey($"RoleClaims[{i}].Selected")) return PermissionFormError();

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var selected = new HashSet<string>(StringComparer.Ordinal);
            foreach (var claim in submitted)
            {
                if (claim == null || claim.Type != "Permission" || string.IsNullOrWhiteSpace(claim.Value) ||
                    !allowed.Contains(claim.Value) || !seen.Add(claim.Value))
                    return PermissionFormError();
                if (claim.Selected) selected.Add(claim.Value);
            }
            if (!seen.SetEquals(allowed)) return PermissionFormError();

            try
            {
                await using var transaction = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
                var role = await _roleManager.FindByIdAsync(model.RoleId);
                if (role == null) return NotFound();
                if (string.Equals(role.Name, Constants.SystemRoles.Developer, StringComparison.OrdinalIgnoreCase)) return Forbid();
                var existing = (await _roleManager.GetClaimsAsync(role)).Where(c => c.Type == "Permission").ToList();
                var retained = new HashSet<string>(StringComparer.Ordinal);
                foreach (var group in existing.GroupBy(c => c.Value, StringComparer.Ordinal))
                {
                    if (selected.Contains(group.Key) && group.Count() == 1)
                    {
                        retained.Add(group.Key);
                        continue;
                    }
                    // RoleStore removes all matching type/value rows; restore one below if selected.
                    var result = await _roleManager.RemoveClaimAsync(role, group.First());
                    if (!result.Succeeded) throw new InvalidOperationException("Permission removal failed.");
                }
                foreach (var permission in selected.Except(retained))
                {
                    var result = await _roleManager.AddClaimAsync(role, new System.Security.Claims.Claim("Permission", permission));
                    if (!result.Succeeded) throw new InvalidOperationException("Permission assignment failed.");
                }
                await transaction.CommitAsync();
                AuditRole("PermissionsUpdated", role.Id);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Role permission update failed. RoleId: {RoleId}", roleId);
                TempData["ErrorMessage"] = "ذخیره دسترسی‌ها انجام نشد؛ تغییرات ناقص ثبت نمی‌شوند.";
                return RedirectToAction(nameof(ManagePermissions), new { id = model.RoleId });
            }
            TempData["SuccessMessage"] = "دسترسی‌های نقش با موفقیت به‌روزرسانی شد.";
            TempData["PermissionsUpdated"] = true;
            return RedirectToAction(nameof(Index));
        }

        private IActionResult PermissionFormError()
        {
            TempData["ErrorMessage"] = "اطلاعات فرم دسترسی‌ها ناقص یا نامعتبر است. هیچ تغییری ثبت نشد.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<bool> IsCurrentDeveloperAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            return user != null && user.IsActive && await _userManager.IsInRoleAsync(user, Constants.SystemRoles.Developer);
        }

        private void AuditRole(string operation, int roleId)
        {
            try { _logger.LogInformation("Role operation {Operation}. ActorId: {ActorId}; RoleId: {RoleId}", operation, _userManager.GetUserId(User), roleId); }
            catch { /* Logging must not alter a committed result. */ }
        }
    }
}
