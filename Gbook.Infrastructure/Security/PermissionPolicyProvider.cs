#nullable enable annotations
using Gbook.Infrastructure.DbTools;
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
        private static readonly System.Collections.Generic.HashSet<string> KnownPermissions =
            Permissions.GenerateAllPermissions(true).Select(p => p.PolicyName)
                .ToHashSet(StringComparer.Ordinal);

        public PermissionPolicyProvider(IOptions<AuthorizationOptions> options) : base(options) { }

        public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
        {
            var policy = await base.GetPolicyAsync(policyName);
            if (policy != null || !policyName.StartsWith("Permissions.", StringComparison.OrdinalIgnoreCase))
                return policy;

            var builder = new AuthorizationPolicyBuilder().RequireAuthenticatedUser();
            if (!KnownPermissions.Contains(policyName))
                return builder.RequireAssertion(_ => false).Build();

            return builder.AddRequirements(new PermissionRequirement(policyName)).Build();
        }
    }
}
