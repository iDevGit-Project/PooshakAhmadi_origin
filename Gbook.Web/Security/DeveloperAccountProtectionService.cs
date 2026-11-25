using Gbook.Domain.Common;
using Gbook.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

namespace Gbook.Web.Security
{
    public sealed class DeveloperAccountProtectionService
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public DeveloperAccountProtectionService(
            UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        // ==========================================
        // Check Current User Developer Role
        // ==========================================

        public async Task<bool> IsDeveloperAsync(
            ClaimsPrincipal principal)
        {
            if (principal?.Identity?.IsAuthenticated != true)
                return false;

            var currentUser =
                await _userManager.GetUserAsync(principal);

            if (currentUser == null || !currentUser.IsActive)
                return false;

            return await _userManager.IsInRoleAsync(
                currentUser,
                SystemRoles.Developer);
        }

        // ==========================================
        // Check Whether Target Account Is Protected
        // ==========================================

        public async Task<bool> IsProtectedDeveloperAsync(
            ApplicationUser targetUser)
        {
            if (targetUser == null)
                return false;

            return await _userManager.IsInRoleAsync(
                targetUser,
                SystemRoles.Developer);
        }

        // ==========================================
        // Access To Target Account
        // ==========================================

        public async Task<bool> CanAccessUserAsync(
            ClaimsPrincipal principal,
            ApplicationUser targetUser)
        {
            if (principal?.Identity?.IsAuthenticated != true)
                return false;

            if (targetUser == null)
                return false;

            var currentUser =
                await _userManager.GetUserAsync(principal);

            if (currentUser == null || !currentUser.IsActive)
                return false;

            // Developer has the highest account access.
            if (await _userManager.IsInRoleAsync(
                    currentUser,
                    SystemRoles.Developer))
            {
                return true;
            }

            // Nobody else can access a Developer account.
            if (await IsProtectedDeveloperAsync(targetUser))
                return false;

            // Further role-based and permission-based
            // authorization must be checked by the caller.
            return true;
        }

        // ==========================================
        // Prevent Developer Role Assignment
        // ==========================================

        public async Task<bool> CanAssignDeveloperRoleAsync(
            ClaimsPrincipal principal)
        {
            return await IsDeveloperAsync(principal);
        }
    }
}
