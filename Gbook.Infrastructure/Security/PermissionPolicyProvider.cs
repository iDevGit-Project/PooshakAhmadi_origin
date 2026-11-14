using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Infrastructure.Security
{
    public class PermissionPolicyProvider : DefaultAuthorizationPolicyProvider
    {
        public PermissionPolicyProvider(IOptions<AuthorizationOptions> options)
            : base(options)
        {
        }

        public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
        {
            // ۱. ابتدا بررسی می‌کنیم که آیا این پالیسی به صورت عادی در Program.cs ثبت شده است یا خیر
            var policy = await base.GetPolicyAsync(policyName);

            if (policy == null)
            {
                // ۲. اگر ثبت نشده بود و نام آن با "Permissions." شروع می‌شد، یک پالیسی پویا می‌سازیم
                if (policyName.StartsWith("Permissions.", StringComparison.OrdinalIgnoreCase))
                {
                    var policyBuilder = new AuthorizationPolicyBuilder();

                    // بررسی می‌کنیم که آیا کاربر ادعایی (Claim) از نوع "Permission" و با مقدار policyName دارد یا خیر
                    // این دقیقاً مطابق با کدی است که در متد POST مدیریت نقش‌ها ذخیره کرده‌اید
                    policyBuilder.RequireClaim("Permission", policyName);

                    return policyBuilder.Build();
                }
            }

            return policy;
        }
    }
}
