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
    [Authorize]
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

        //[HttpGet]
        //public async Task<IActionResult> Index()
        //{
        //    bool isCurrentUserDeveloper = User.IsInRole(Constants.SystemRoles.Developer);

        //    ViewBag.TotalUsers = await _userManager.Users.CountAsync(u => u.IsActive);

        //    var query = _roleManager.Roles.AsQueryable();

        //    if (!isCurrentUserDeveloper)
        //    {
        //        query = query.Where(r => r.Name != Constants.SystemRoles.Developer);
        //    }

        //    var roles = await query
        //        .Select(r => new RoleViewModel
        //        {
        //            Id = r.Id.ToString(),
        //            Name = r.Name,
        //            DisplayName = r.DisplayName
        //        })
        //        .ToListAsync();

        //    return View(roles);
        //}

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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var role = await _roleManager.FindByIdAsync(id);
            if (role == null)
                return NotFound();

            if (role.Name == Constants.SystemRoles.Developer && !User.IsInRole(Constants.SystemRoles.Developer))
            {
                TempData["ErrorMessage"] = "شما اجازه حذف نقش توسعه‌دهنده را ندارید.";
                return RedirectToAction(nameof(Index));
            }

            var result = await _roleManager.DeleteAsync(role);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "نقش با موفقیت حذف شد.";
            }
            else
            {
                TempData["ErrorMessage"] = "خطایی در حذف نقش رخ داد.";
            }

            return RedirectToAction(nameof(Index));
        }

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

        [HttpGet]
        public async Task<IActionResult> ManagePermissions(string id)
        {
            var role = await _roleManager.FindByIdAsync(id);
            if (role == null)
                return NotFound();

            bool isCurrentUserDeveloper = User.IsInRole(Constants.SystemRoles.Developer);

            if (role.Name == Constants.SystemRoles.Developer && !isCurrentUserDeveloper)
            {
                TempData["ErrorMessage"] = "شما اجازه مشاهده یا مدیریت دسترسی‌های نقش توسعه‌دهنده را ندارید.";
                return RedirectToAction(nameof(Index));
            }

            var model = new ManagePermissionsViewModel
            {
                RoleId = role.Id.ToString(),
                RoleName = role.Name,
                RoleDisplayName = role.DisplayName,
                RoleClaims = new List<RoleClaimViewModel>()
            };

            var existingRoleClaims = await _roleManager.GetClaimsAsync(role);
            var allPermissions = Permissions.GenerateAllPermissions(isCurrentUserDeveloper);

            foreach (var permission in allPermissions)
            {
                var roleClaim = new RoleClaimViewModel
                {
                    Type = "Permission",
                    Value = permission.PolicyName,
                    DisplayName = permission.DisplayName,
                    GroupName = permission.GroupName,
                    Selected = role.Name == Constants.SystemRoles.Developer
                               || existingRoleClaims.Any(c => c.Type == "Permission" && c.Value == permission.PolicyName)
                };
                model.RoleClaims.Add(roleClaim);
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ManagePermissions(ManagePermissionsViewModel model)
        {
            var role = await _roleManager.FindByIdAsync(model.RoleId);
            if (role == null)
                return NotFound();

            bool isCurrentUserDeveloper = User.IsInRole(Constants.SystemRoles.Developer);

            if (role.Name == Constants.SystemRoles.Developer && !isCurrentUserDeveloper)
            {
                TempData["ErrorMessage"] = "شما اجازه ویرایش دسترسی‌های نقش توسعه‌دهنده را ندارید.";
                return RedirectToAction(nameof(Index));
            }

            var allowedPermissions = Permissions.GenerateAllPermissions(isCurrentUserDeveloper)
                                                          .Select(p => p.PolicyName).ToList();

            var existingClaims = await _roleManager.GetClaimsAsync(role);

            var claimsToRemove = existingClaims.Where(c => c.Type == "Permission" && allowedPermissions.Contains(c.Value)).ToList();
            foreach (var claim in claimsToRemove)
            {
                await _roleManager.RemoveClaimAsync(role, claim);
            }

            var selectedClaims = model.RoleClaims.Where(a => a.Selected && allowedPermissions.Contains(a.Value)).ToList();
            foreach (var claim in selectedClaims)
            {
                await _roleManager.AddClaimAsync(role, new System.Security.Claims.Claim("Permission", claim.Value));
            }

            TempData["SuccessMessage"] = "دسترسی‌های نقش با موفقیت بروزرسانی شد.";
            TempData["PermissionsUpdated"] = true;

            return RedirectToAction(nameof(Index));
        }
    }
}
