using Gbook.Domain.Common;
using Gbook.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;


namespace Gbook.Infrastructure.DbTools
{
    public static class DbInitializer
    {
        private const string PermissionClaimType = "Permission";

        public static async Task SeedRolesAndUsersAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var configuration = serviceProvider.GetRequiredService<IConfiguration>();

            // All five roles are retained; Developer is the highest role.
            var systemRoles = new Dictionary<string, string>
            {
                { SystemRoles.Developer, "توسعه‌دهنده سیستم" },
                { SystemRoles.SuperAdmin, "مدیر ارشد فروشگاه" },
                { SystemRoles.Admin, "مدیر فروشگاه" },
                { SystemRoles.Buyer, "خریدار" },
                { SystemRoles.User, "کاربر عادی" }
            };

            foreach (var role in systemRoles)
            {
                if (await roleManager.RoleExistsAsync(role.Key))
                    continue;

                var result = await roleManager.CreateAsync(new ApplicationRole
                {
                    Name = role.Key,
                    DisplayName = role.Value
                });
                EnsureSucceeded(result, $"Create role '{role.Key}'");
            }

            // Developer gets ALL defined permissions (including DeveloperOnly).
            await AddMissingPermissionsAsync(
                roleManager,
                SystemRoles.Developer,
                Permissions.GenerateAllPermissions(isDeveloper: true).Select(p => p.PolicyName));

            // SuperAdmin gets all ordinary permissions, never DeveloperOnly.
            await AddMissingPermissionsAsync(
                roleManager,
                SystemRoles.SuperAdmin,
                Permissions.GenerateAllPermissions(isDeveloper: false).Select(p => p.PolicyName));

            // Preserve the project's current Admin permission set.
            await AddMissingPermissionsAsync(
                roleManager,
                SystemRoles.Admin,
                Permissions.GenerateAllPermissions(isDeveloper: false).Select(p => p.PolicyName));

            // The password is read ONLY when the account must be created.
            // Existing accounts are never reset or silently granted a privileged role.
            await EnsureBootstrapUserAsync(userManager, configuration, "Developer", SystemRoles.Developer);
            await EnsureBootstrapUserAsync(userManager, configuration, "SuperAdmin", SystemRoles.SuperAdmin);
            await EnsureBootstrapUserAsync(userManager, configuration, "Admin", SystemRoles.Admin);
        }

        private static async Task AddMissingPermissionsAsync(
            RoleManager<ApplicationRole> roleManager,
            string roleName,
            IEnumerable<string> permissionNames)
        {
            var role = await roleManager.FindByNameAsync(roleName)
                ?? throw new InvalidOperationException($"Role not found: {roleName}");

            var existing = (await roleManager.GetClaimsAsync(role))
                .Where(c => c.Type == PermissionClaimType)
                .Select(c => c.Value)
                .ToHashSet(StringComparer.Ordinal);

            foreach (var name in permissionNames.Distinct(StringComparer.Ordinal))
            {
                if (!existing.Add(name))
                    continue;

                var result = await roleManager.AddClaimAsync(
                    role, new Claim(PermissionClaimType, name));
                EnsureSucceeded(result, $"Add permission '{name}' to '{roleName}'");
            }
        }

        private static async Task EnsureBootstrapUserAsync(
            UserManager<ApplicationUser> userManager,
            IConfiguration configuration,
            string configurationName,
            string roleName)
        {
            var section = configuration.GetSection($"BootstrapUsers:{configurationName}");
            var username = Required(section, "UserName", configurationName);
            var email = Required(section, "Email", configurationName);

            var existingUser = await userManager.FindByNameAsync(username);
            if (existingUser != null)
            {
                if (!string.Equals(existingUser.Email, email, StringComparison.OrdinalIgnoreCase) ||
                    !await userManager.IsInRoleAsync(existingUser, roleName))
                {
                    throw new InvalidOperationException(
                        $"Existing '{configurationName}' account does not match its email/role. " +
                        "Manual review is required; no automatic privilege elevation was performed.");
                }
                return;
            }

            // Reject a second account using the email of an existing account.
            if (await userManager.FindByEmailAsync(email) != null)
                throw new InvalidOperationException($"Bootstrap email is already in use: {configurationName}");

            var password = Required(section, "Password", configurationName);
            var firstName = Required(section, "FirstName", configurationName);
            var lastName = Required(section, "LastName", configurationName);

            var user = new ApplicationUser
            {
                UserName = username,
                Email = email,
                FirstName = firstName,
                LastName = lastName,
                EmailConfirmed = false,
                PhoneNumber = section["PhoneNumber"],
                PhoneNumberConfirmed = false,
                TwoFactorEnabled = false,
                IsActive = true
            };

            // Identity validates the configured password policy; do not log passwords.
            var createResult = await userManager.CreateAsync(user, password);
            EnsureSucceeded(createResult, $"Create '{configurationName}' user");

            var roleResult = await userManager.AddToRoleAsync(user, roleName);
            EnsureSucceeded(roleResult, $"Assign '{configurationName}' role");
        }

        private static string Required(IConfiguration section, string key, string roleName)
        {
            var value = section[key];
            if (string.IsNullOrWhiteSpace(value))
                throw new InvalidOperationException(
                    $"Missing configuration: BootstrapUsers:{roleName}:{key}");
            return value;
        }

        private static void EnsureSucceeded(IdentityResult result, string operation)
        {
            if (result.Succeeded)
                return;
            var errors = string.Join(" | ", result.Errors.Select(x => x.Description));
            throw new InvalidOperationException($"{operation} failed: {errors}");
        }
    }
}
