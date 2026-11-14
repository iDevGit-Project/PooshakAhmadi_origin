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

        public ProfileService(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<UserProfileDto?> GetProfileAsync(int userId)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null) return null;

            return new UserProfileDto
            {
                PhoneNumber = user.PhoneNumber!,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email // <-- ارسال ایمیل به فرانت‌اند اضافه شد
            };
        }

        public async Task<bool> UpdateProfileAsync(int userId, UpdateProfileDto dto)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null) return false;

            // آپدیت تمام فیلدهای ارسالی از فرم
            user.FirstName = dto.FirstName;
            user.LastName = dto.LastName;
            user.Email = dto.Email; // <-- آپدیت کردن ایمیل اضافه شد

            // اگر بخواهید نام کاربری را هم با ایمیل یکسان کنید، این خط را اضافه کنید
            // user.UserName = dto.Email;

            var result = await _userManager.UpdateAsync(user);
            return result.Succeeded;
        }
    }
}
