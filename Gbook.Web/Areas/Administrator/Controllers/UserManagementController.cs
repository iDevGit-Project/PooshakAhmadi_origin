using Gbook.Domain.Entities;
using Gbook.Web.Areas.Administrator.Controllers;
using Gbook.Web.Areas.Administrator.Models;
using Gbook.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic;

namespace Gbook.Web.Areas.Administrator.Controllers
{
    [Area("Administrator")]
    [Route("Administrator/Users")]
    [Authorize(
        Roles =
            Constants.SystemRoles.Developer + "," +
            Constants.SystemRoles.SuperAdmin)]
    public class UserManagementController : AdminBaseController
    {
        private readonly UserManager<ApplicationUser> _userManager;

        private readonly DeveloperAccountProtectionService
            _developerProtection;

        private readonly ILogger<UserManagementController> _logger;

        public UserManagementController(
            UserManager<ApplicationUser> userManager,
            DeveloperAccountProtectionService developerProtection,
            ILogger<UserManagementController> logger)
        {
            _userManager = userManager;
            _developerProtection = developerProtection;
            _logger = logger;
        }

        // ==========================================
        // GET: /Administrator/Users
        // Secure paginated users list
        // ==========================================

        [HttpGet("")]
        public async Task<IActionResult> Index(
            int page = 1,
            int pageSize = 20,
            string? search = null)
        {
            if (page < 1)
                page = 1;

            if (pageSize < 1 || pageSize > 100)
                pageSize = 20;

            // --------------------------------------
            // 1. Resolve authenticated user
            // --------------------------------------

            var currentUser =
                await _userManager.GetUserAsync(User);

            if (currentUser == null || !currentUser.IsActive)
                return Forbid();

            var isDeveloper =
                await _developerProtection.IsDeveloperAsync(User);

            // --------------------------------------
            // 2. Prepare users query
            // --------------------------------------

            var query = _userManager.Users.AsNoTracking();

            // --------------------------------------
            // 3. Protect privileged accounts
            // --------------------------------------

            if (!isDeveloper)
            {
                // Developer accounts are invisible
                // to SuperAdmin.

                var developerUsers =
                    await _userManager.GetUsersInRoleAsync(
                        Constants.SystemRoles.Developer);

                var protectedIds = developerUsers
                    .Select(x => x.Id)
                    .ToArray();

                query = query.Where(
                    x => !protectedIds.Contains(x.Id));

                // SuperAdmin must not enumerate
                // other SuperAdmin accounts.

                var superAdminUsers =
                    await _userManager.GetUsersInRoleAsync(
                        Constants.SystemRoles.SuperAdmin);

                var otherSuperAdminIds = superAdminUsers
                    .Where(x => x.Id != currentUser.Id)
                    .Select(x => x.Id)
                    .ToArray();

                query = query.Where(
                    x => !otherSuperAdminIds.Contains(x.Id));
            }

            // --------------------------------------
            // 4. Search within authorized scope
            // --------------------------------------

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(x =>
                    (x.UserName != null &&
                     x.UserName.Contains(search)) ||

                    (x.FirstName != null &&
                     x.FirstName.Contains(search)) ||

                    (x.LastName != null &&
                     x.LastName.Contains(search)) ||

                    (x.Email != null &&
                     x.Email.Contains(search)));
            }

            // --------------------------------------
            // 5. Pagination
            // --------------------------------------

            var totalUsers = await query.CountAsync();

            var users = await query
                .OrderBy(x => x.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // --------------------------------------
            // 6. Build safe response
            // --------------------------------------

            var result = new List<object>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);

                result.Add(new
                {
                    user.Id,
                    user.UserName,
                    user.FirstName,
                    user.LastName,
                    user.Email,
                    user.IsActive,
                    Roles = roles
                });
            }

            return Ok(new
            {
                TotalUsers = totalUsers,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling(
                    totalUsers / (double)pageSize),
                Users = result
            });
        }

        // ==========================================
        // GET: /Administrator/Users/Details/5
        // Secure user details
        // ==========================================

        [HttpGet("Details/{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            if (id <= 0)
                return NotFound();

            // --------------------------------------
            // 1. Resolve target account
            // --------------------------------------

            var targetUser =
                await _userManager.FindByIdAsync(
                    id.ToString());

            if (targetUser == null)
                return NotFound();

            // --------------------------------------
            // 2. Enforce Developer protection
            // --------------------------------------

            var canAccess =
                await _developerProtection.CanAccessUserAsync(
                    User,
                    targetUser);

            if (!canAccess)
            {
                _logger.LogWarning(
                    "Unauthorized user details access denied.");

                return NotFound();
            }

            // --------------------------------------
            // 3. Enforce SuperAdmin hierarchy
            // --------------------------------------

            var isDeveloper =
                await _developerProtection.IsDeveloperAsync(User);

            if (!isDeveloper)
            {
                var currentUser =
                    await _userManager.GetUserAsync(User);

                if (currentUser == null || !currentUser.IsActive)
                    return Forbid();

                var targetIsSuperAdmin =
                    await _userManager.IsInRoleAsync(
                        targetUser,
                        Constants.SystemRoles.SuperAdmin);

                if (targetIsSuperAdmin &&
                    targetUser.Id != currentUser.Id)
                {
                    return NotFound();
                }
            }

            // --------------------------------------
            // 4. Return authorized information
            // --------------------------------------

            var roles = await _userManager.GetRolesAsync(
                targetUser);

            return Ok(new
            {
                targetUser.Id,
                targetUser.UserName,
                targetUser.FirstName,
                targetUser.LastName,
                targetUser.Email,
                targetUser.PhoneNumber,
                targetUser.IsActive,
                targetUser.EmailConfirmed,
                targetUser.TwoFactorEnabled,
                Roles = roles
            });
        }

        // ==========================================
        // Reset SuperAdmin Password - GET
        // Developer Only
        // ==========================================

        [HttpGet("ResetSuperAdminPassword")]
        [Authorize(Roles = Constants.SystemRoles.Developer)]
        public async Task<IActionResult> ResetSuperAdminPassword()
        {
            if (!await _developerProtection.IsDeveloperAsync(User))
                return Forbid();

            return View(new ResetSuperAdminPasswordViewModel());
        }

        // ==========================================
        // Reset SuperAdmin Password - POST
        // Developer Only
        // ==========================================

        [HttpPost("ResetSuperAdminPassword")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Constants.SystemRoles.Developer)]
        public async Task<IActionResult> ResetSuperAdminPassword(
            ResetSuperAdminPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // 1. Resolve authenticated Developer
            var developer = await _userManager.GetUserAsync(User);

            if (developer == null || !developer.IsActive)
                return Forbid();

            if (!await _developerProtection.IsDeveloperAsync(User))
                return Forbid();

            // 2. Re-authenticate Developer
            var validDeveloperPassword =
                await _userManager.CheckPasswordAsync(
                    developer,
                    model.DeveloperPassword);

            if (!validDeveloperPassword)
            {
                _logger.LogWarning(
                    "SuperAdmin password reset denied: Developer re-authentication failed. ActorId: {ActorId}",
                    developer.Id);

                ModelState.AddModelError(
                    nameof(model.DeveloperPassword),
                    "رمز عبور فعلی Developer صحیح نیست.");

                return View(model);
            }

            // 3. Locate the existing SuperAdmin account
            var targetUser = await _userManager.FindByNameAsync(
                "superadmin_username");

            if (targetUser == null)
                return NotFound();

            // 4. Verify target role
            var isSuperAdmin = await _userManager.IsInRoleAsync(
                targetUser,
                Constants.SystemRoles.SuperAdmin);

            var isDeveloperTarget = await _userManager.IsInRoleAsync(
                targetUser,
                Constants.SystemRoles.Developer);

            if (!isSuperAdmin || isDeveloperTarget)
            {
                _logger.LogWarning(
                    "SuperAdmin password reset denied: invalid target account. ActorId: {ActorId}",
                    developer.Id);

                return Forbid();
            }

            // 5. Generate reset token
            var token = await _userManager
                .GeneratePasswordResetTokenAsync(targetUser);

            // 6. Reset password using ASP.NET Core Identity
            var result = await _userManager.ResetPasswordAsync(
                targetUser,
                token,
                model.NewPassword);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(
                        nameof(model.NewPassword),
                        error.Description);
                }

                return View(model);
            }

            // 7. Clear previous failed attempts
            var resetAttempts = await _userManager
                .ResetAccessFailedCountAsync(targetUser);

            if (!resetAttempts.Succeeded)
            {
                _logger.LogWarning(
                    "Password reset succeeded, but clearing failed login attempts did not succeed. TargetId: {TargetId}",
                    targetUser.Id);
            }

            // 8. Audit without recording passwords
            _logger.LogInformation(
                "SuperAdmin password reset completed. ActorId: {ActorId}, TargetId: {TargetId}",
                developer.Id,
                targetUser.Id);

            TempData["SuccessMessage"] =
                "رمز عبور حساب SuperAdmin با موفقیت بازنشانی شد.";

            return RedirectToAction(
                nameof(ResetSuperAdminPassword));
        }
    }
}
