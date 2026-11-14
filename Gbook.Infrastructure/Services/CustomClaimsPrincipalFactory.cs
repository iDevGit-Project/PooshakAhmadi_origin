using Gbook.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using System.Security.Claims;


namespace Gbook.Infrastructure.Services
{
    public class CustomClaimsPrincipalFactory : UserClaimsPrincipalFactory<ApplicationUser, ApplicationRole>
    {
        public CustomClaimsPrincipalFactory(
            UserManager<ApplicationUser> userManager,
            RoleManager<ApplicationRole> roleManager,
            IOptions<IdentityOptions> optionsAccessor)
            : base(userManager, roleManager, optionsAccessor)
        {
        }

        public override async Task<ClaimsPrincipal> CreateAsync(ApplicationUser user)
        {
            // ابتدا متد پایه را فراخوانی می‌کنیم تا کلیم‌های پیش‌فرض (شامل نام کاربری، شناسه و...) ساخته شوند
            var principal = await base.CreateAsync(user);
            var identity = (ClaimsIdentity)principal.Identity;

            // دریافت نام نقش‌های کاربر
            var userRoles = await UserManager.GetRolesAsync(user);

            foreach (var roleName in userRoles)
            {
                // ===== خط کلیدی و اصلاح شده در اینجا اضافه می‌شود =====
                // خودِ نام نقش را به عنوان یک کلیم از نوع Role اضافه می‌کنیم
                identity.AddClaim(new Claim(ClaimTypes.Role, roleName));

                // پیدا کردن شیء نقش از دیتابیس برای خواندن کلیم‌های دیگر آن
                var role = await RoleManager.FindByNameAsync(roleName);
                if (role != null)
                {
                    // دریافت کلیم‌های اختصاص داده شده به نقش
                    var roleClaims = await RoleManager.GetClaimsAsync(role);

                    foreach (var claim in roleClaims)
                    {
                        // اضافه کردن کلیم‌های نقش به هویت کاربر
                        identity.AddClaim(claim); // نیازی به ساخت new Claim نیست چون roleClaims از قبل از نوع Claim است
                    }
                }
            }

            return principal;
        }
    }

    //public class CustomClaimsPrincipalFactory : UserClaimsPrincipalFactory<ApplicationUser, ApplicationRole>
    //{
    //    public CustomClaimsPrincipalFactory(
    //        UserManager<ApplicationUser> userManager,
    //        RoleManager<ApplicationRole> roleManager,
    //        IOptions<IdentityOptions> optionsAccessor)
    //        : base(userManager, roleManager, optionsAccessor)
    //    {
    //    }

    //    public override async Task<ClaimsPrincipal> CreateAsync(ApplicationUser user)
    //    {
    //        var principal = await base.CreateAsync(user);
    //        var identity = (ClaimsIdentity)principal.Identity;

    //        // دریافت نام نقش‌های کاربر
    //        var userRoles = await UserManager.GetRolesAsync(user);

    //        foreach (var roleName in userRoles)
    //        {
    //            // پیدا کردن نقش از دیتابیس
    //            var role = await RoleManager.FindByNameAsync(roleName);
    //            if (role != null)
    //            {
    //                // دریافت کلیم‌های اختصاص داده شده به نقش (که در عکس شما وجود دارد)
    //                var roleClaims = await RoleManager.GetClaimsAsync(role);

    //                foreach (var claim in roleClaims)
    //                {
    //                    // اضافه کردن کلیم‌ها به هویت کاربر
    //                    identity.AddClaim(new Claim(claim.Type, claim.Value));
    //                }
    //            }
    //        }

    //        return principal;
    //    }
    //}
}
