using Gbook.Domain.Common;
using Gbook.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;


namespace Gbook.Infrastructure.DbTools
{
    public static class DbInitializer
    {
        public static async Task SeedRolesAndUsersAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            // 1. ایجاد تمامی نقش‌های سیستم به همراه توضیحات با استفاده از SystemRoles
            var systemRoles = new Dictionary<string, string>
        {
            { SystemRoles.Developer, "توسعه‌دهنده" },
            { SystemRoles.Admin, "مدیر سیستم" },
            { SystemRoles.Buyer, "خریدار" },
            { SystemRoles.User, "کاربر عادی" }
        };

            foreach (var role in systemRoles)
            {
                if (!await roleManager.RoleExistsAsync(role.Key))
                {
                    await roleManager.CreateAsync(new ApplicationRole
                    {
                        Name = role.Key,
                        DisplayName = role.Value
                    });
                }
            }

            // --- بخش جدید: تخصیص دسترسی‌ها (Permissions) به نقش‌ها در دیتابیس ---

            // الف) تخصیص تمام دسترسی‌ها (حتی DeveloperOnly) به نقش Developer
            var developerRole = await roleManager.FindByNameAsync(SystemRoles.Developer);
            if (developerRole != null)
            {
                var allDevPermissions = Permissions.GenerateAllPermissions(isDeveloper: true);
                var devClaims = await roleManager.GetClaimsAsync(developerRole);
                var existingDevPermissionClaims = devClaims.Where(c => c.Type == "Permission").Select(c => c.Value).ToList();

                foreach (var permission in allDevPermissions)
                {
                    if (!existingDevPermissionClaims.Contains(permission.PolicyName))
                    {
                        await roleManager.AddClaimAsync(developerRole, new Claim("Permission", permission.PolicyName));
                    }
                }
            }

            // ب) تخصیص تمام دسترسی‌های عادی (بدون DeveloperOnly) به نقش Admin
            var adminRole = await roleManager.FindByNameAsync(SystemRoles.Admin);
            if (adminRole != null)
            {
                var allAdminPermissions = Permissions.GenerateAllPermissions(isDeveloper: false);
                var adminClaims = await roleManager.GetClaimsAsync(adminRole);
                var existingAdminPermissionClaims = adminClaims.Where(c => c.Type == "Permission").Select(c => c.Value).ToList();

                foreach (var permission in allAdminPermissions)
                {
                    if (!existingAdminPermissionClaims.Contains(permission.PolicyName))
                    {
                        await roleManager.AddClaimAsync(adminRole, new Claim("Permission", permission.PolicyName));
                    }
                }
            }
            // ---------------------------------------------------------------------

            // 2. ایجاد کاربر Developer
            var developerEmail = "info@webnext.ir";
            var developerUserName = "09171279764"; // نام کاربری واقعی را اینجا قرار دهید

            if (await userManager.FindByNameAsync(developerUserName) == null)
            {
                var devUser = new ApplicationUser
                {
                    UserName = developerUserName,
                    Email = developerEmail,
                    FirstName = "حامد",
                    LastName = "شریعتی مهر",
                    EmailConfirmed = true,
                    PhoneNumber = developerUserName,
                    PhoneNumberConfirmed = true,
                    TwoFactorEnabled = true,
                    IsActive = true
                };

                var result = await userManager.CreateAsync(devUser, "IT@Dmin3690");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(devUser, SystemRoles.Developer);
                }
                else
                {
                    var errors = string.Join(" | ", result.Errors.Select(e => e.Description));
                    throw new Exception($"خطا در ساخت کاربر Developer: {errors}");
                }
            }

            // 3. ایجاد کاربر Admin
            var adminEmail = "info@pooshakahmadi.ir";
            var adminUserName = "09171399408"; // نام کاربری واقعی را اینجا قرار دهید

            if (await userManager.FindByNameAsync(adminUserName) == null)
            {
                var adminUser = new ApplicationUser
                {
                    UserName = adminUserName,
                    Email = adminEmail,
                    FirstName = "علی",
                    LastName = "سروقد",
                    EmailConfirmed = true,
                    PhoneNumber = adminUserName,
                    PhoneNumberConfirmed = true,
                    TwoFactorEnabled = true,
                    IsActive = true
                };

                var result = await userManager.CreateAsync(adminUser, "Admin@123456");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, SystemRoles.Admin);
                }
                else
                {
                    var errors = string.Join(" | ", result.Errors.Select(e => e.Description));
                    throw new Exception($"خطا در ساخت کاربر Admin: {errors}");
                }
            }
        }
    }
}
