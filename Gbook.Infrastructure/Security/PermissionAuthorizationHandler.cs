using Microsoft.AspNetCore.Authorization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Infrastructure.Security
{
    public class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
    {
        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
        {
            // کاربر اصلاً لاگین نکرده است
            if (context.User == null)
                return Task.CompletedTask;

            // 1. دور زدن محدودیت‌ها برای Developer (دسترسی نامحدود)
            if (context.User.IsInRole("Developer"))
            {
                context.Succeed(requirement);
                return Task.CompletedTask;
            }

            // 2. بررسی دسترسی برای سایر نقش‌ها
            var hasPermission = context.User.HasClaim(c => c.Type == "Permission" && c.Value == requirement.Permission);
            if (hasPermission)
            {
                context.Succeed(requirement);
            }

            return Task.CompletedTask;
        }
    }
}
