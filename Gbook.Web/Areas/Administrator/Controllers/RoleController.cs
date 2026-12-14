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
    public partial class RoleController(RoleManager<ApplicationRole> roleManager, UserManager<ApplicationUser> userManager,
        Gbook.Domain.Context.ApplicationDbContext db, ILogger<RoleController> logger)
        : RolePermissionsBase(roleManager, userManager, db, logger)
    {
        protected override bool Delegated => false;

        [HttpGet]
        public async Task<IActionResult> Index(int loginPage = 1, int operationPage = 1)
        {
            if (!await IsCurrentDeveloperAsync()) return Forbid();
            ViewBag.TotalUsers = await _userManager.Users.CountAsync(u => u.IsActive);

            var query = _roleManager.Roles.AsNoTracking().OrderBy(r => r.Name);

            var roles = await query
                .Select(r => new RoleViewModel
                {
                    Id = r.Id.ToString(),
                    Name = r.Name,
                    DisplayName = r.DisplayName,
                    IsSuspended = _db.RoleClaims.Any(c => c.RoleId == r.Id &&
                        c.ClaimType == ApplicationRole.Suspension && c.ClaimValue == "1"),
                    MemberCount = _db.UserRoles.Count(m => m.RoleId == r.Id)
                })
                .ToListAsync();

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Forbid();
            var viewModel = await LoadRoleTabs(user, roles, loginPage, operationPage);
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

        private async Task<bool> IsCurrentDeveloperAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            return user != null && user.IsActive && await _userManager.IsInRoleAsync(user, Constants.SystemRoles.Developer);
        }
    }
}
