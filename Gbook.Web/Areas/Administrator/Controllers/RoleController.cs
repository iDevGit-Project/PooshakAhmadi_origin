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

        public RoleController(RoleManager<ApplicationRole> roleManager, UserManager<ApplicationUser> userManager)
        {
            _roleManager = roleManager;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            bool isCurrentUserDeveloper = User.IsInRole(Constants.SystemRoles.Developer);

            ViewBag.TotalUsers = await _userManager.Users.CountAsync(u => u.IsActive);

            var query = _roleManager.Roles.AsQueryable();

            if (!isCurrentUserDeveloper)
            {
                query = query.Where(r => r.Name != Constants.SystemRoles.Developer);
            }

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
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RoleViewModel model)
        {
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
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id))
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
            if (ModelState.IsValid)
            {
                var role = await _roleManager.FindByIdAsync(model.Id);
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
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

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
        public async Task<IActionResult> UploadProfileImage(IFormFile profileImage)
        {
            if (profileImage != null && profileImage.Length > 0)
            {
                string uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "assets", "media", "avatars");

                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                string uniqueFileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(profileImage.FileName);
                string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await profileImage.CopyToAsync(fileStream);
                }

                string dbPath = $"/assets/media/avatars/{uniqueFileName}";

                // --- بخش اضافه‌شده: ذخیره مسیر در دیتابیس ---
                var user = await _userManager.GetUserAsync(User);
                if (user != null)
                {
                    // نکته: نام "ProfileImage" باید دقیقاً مطابق با نام پراپرتی عکس در مدل کاربر (ApplicationUser) شما باشد
                    user.ProfileImage = dbPath;
                    await _userManager.UpdateAsync(user);
                }

                // ارسال dbPath به فرانت‌اند برای آپدیت لحظه‌ای تصویر
                return Json(new { success = true, message = "تصویر پروفایل بروزرسانی شد.", imagePath = dbPath });
            }

            return Json(new { success = false, message = "لطفاً یک تصویر انتخاب کنید." });
        }

        // ==========================================
        // Manage Permissions - GET
        // Developer Only
        // ==========================================

        [HttpGet]
        [Authorize(Roles = Constants.SystemRoles.Developer)]
        public async Task<IActionResult> ManagePermissions(string id)
        {
            // ======================================
            // 1. Validate Role ID
            // ======================================

            if (string.IsNullOrWhiteSpace(id))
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

                        Selected = existingPermissions.Contains(
                                                   permission.PolicyName)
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
            // ======================================
            // 1. Validate Request
            // ======================================

            if (model == null ||
                string.IsNullOrWhiteSpace(model.RoleId))
            {
                return BadRequest();
            }

            // ======================================
            // 2. Find Target Role
            // ======================================

            var role = await _roleManager.FindByIdAsync(
                model.RoleId);

            if (role == null)
                return NotFound();

            // ======================================
            // 3. Protect Developer Role
            // ======================================

            bool isDeveloperRole = string.Equals(
                role.Name,
                Constants.SystemRoles.Developer,
                StringComparison.OrdinalIgnoreCase);

            if (isDeveloperRole)
            {
                // Developer permissions cannot be
                // modified through this endpoint.

                return Forbid();
            }

            // ======================================
            // 4. Define Allowed Permissions
            // ======================================

            // Only non-DeveloperOnly permissions
            // are allowed for other roles.

            var allowedPermissions =
                Permissions.GenerateAllPermissions(
                    isDeveloper: false)
                .Select(x => x.PolicyName)
                .ToHashSet(StringComparer.Ordinal);

            // ======================================
            // 5. Read Submitted Permissions
            // ======================================

            var submittedClaims =
                model.RoleClaims ??
                new List<RoleClaimViewModel>();

            var selectedClaims = submittedClaims
                .Where(x => x != null && x.Selected)
                .ToList();

            // ======================================
            // 6. Validate Submitted Claims
            // ======================================

            // Reject unknown permissions,
            // DeveloperOnly permissions,
            // and malformed permission claims.

            foreach (var claim in selectedClaims)
            {
                if (!string.Equals(
                        claim.Type,
                        "Permission",
                        StringComparison.Ordinal))
                {
                    return BadRequest(
                        "Invalid permission claim type.");
                }

                if (string.IsNullOrWhiteSpace(
                        claim.Value))
                {
                    return BadRequest(
                        "Invalid permission value.");
                }

                if (!allowedPermissions.Contains(
                        claim.Value))
                {
                    return BadRequest(
                        "Unauthorized permission assignment.");
                }
            }

            // ======================================
            // 7. Detect Duplicate Permissions
            // ======================================

            var selectedPermissions = selectedClaims
                .Select(x => x.Value)
                .ToList();

            if (selectedPermissions.Count !=
                selectedPermissions.Distinct(
                    StringComparer.Ordinal).Count())
            {
                return BadRequest(
                    "Duplicate permissions are not allowed.");
            }

            // ======================================
            // 8. Load Existing Claims
            // ======================================

            var existingClaims =
                await _roleManager.GetClaimsAsync(role);

            var existingPermissionClaims =
                existingClaims
                .Where(x => x.Type == "Permission")
                .ToList();

            var selectedPermissionSet =
                selectedPermissions.ToHashSet(
                    StringComparer.Ordinal);

            // ======================================
            // 9. Calculate Claims To Remove
            // ======================================

            // Remove:
            // - Unselected permissions
            // - Unauthorized permissions
            // - Any previously assigned
            //   DeveloperOnly permission

            var claimsToRemove =
                existingPermissionClaims
                .Where(x =>
                    !allowedPermissions.Contains(x.Value) ||
                    !selectedPermissionSet.Contains(x.Value))
                .ToList();

            // ======================================
            // 10. Calculate Claims To Add
            // ======================================

            var existingPermissionSet =
                existingPermissionClaims
                .Select(x => x.Value)
                .ToHashSet(StringComparer.Ordinal);

            var claimsToAdd =
                selectedPermissionSet
                .Except(existingPermissionSet)
                .ToList();

            // ======================================
            // 11. Remove Obsolete Claims
            // ======================================

            foreach (var claim in claimsToRemove)
            {
                var result =
                    await _roleManager.RemoveClaimAsync(
                        role,
                        claim);

                if (!result.Succeeded)
                {
                    var errors = string.Join(
                        " | ",
                        result.Errors.Select(
                            x => x.Description));

                    throw new InvalidOperationException(
                        $"Remove permission failed: {errors}");
                }
            }

            // ======================================
            // 12. Add Selected Claims
            // ======================================

            foreach (var permission in claimsToAdd)
            {
                var result =
                    await _roleManager.AddClaimAsync(
                        role,
                        new System.Security.Claims.Claim(
                            "Permission",
                            permission));

                if (!result.Succeeded)
                {
                    var errors = string.Join(
                        " | ",
                        result.Errors.Select(
                            x => x.Description));

                    throw new InvalidOperationException(
                        $"Add permission failed: {errors}");
                }
            }

            // ======================================
            // 13. Success
            // ======================================

            TempData["SuccessMessage"] =
                "دسترسی‌های نقش با موفقیت به‌روزرسانی شد.";

            TempData["PermissionsUpdated"] = true;

            return RedirectToAction(nameof(Index));
        }
    }
}
