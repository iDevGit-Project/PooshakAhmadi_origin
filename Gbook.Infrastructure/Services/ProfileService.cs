using Gbook.Application.DTOs;
using Gbook.Application.Interfaces.Services;
using Gbook.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Infrastructure.Services
{
    public class ProfileService : IProfileService
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public ProfileService(
            UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        // ==========================================
        // Get Current User Profile
        // ==========================================

        public async Task<UserProfileDto?> GetProfileAsync(
            int userId)
        {
            if (userId <= 0)
                return null;

            var user = await _userManager.FindByIdAsync(
                userId.ToString());

            if (user == null || !user.IsActive)
                return null;

            return new UserProfileDto
            {
                PhoneNumber = user.PhoneNumber ?? string.Empty,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email
            };
        }

        // ==========================================
        // Update Current User Profile
        // ==========================================

        public async Task<bool> UpdateProfileAsync(
            int userId,
            UpdateProfileDto dto)
        {
            if (userId <= 0 || dto == null)
                return false;

            var user = await _userManager.FindByIdAsync(
                userId.ToString());

            if (user == null || !user.IsActive)
                return false;

            // Only editable profile fields.
            // Role, UserName, Password and IsActive
            // cannot be modified by this method.

            user.FirstName = dto.FirstName;
            user.LastName = dto.LastName;
            user.Email = dto.Email;

            var result = await _userManager.UpdateAsync(user);

            return result.Succeeded;
        }
    }
}
