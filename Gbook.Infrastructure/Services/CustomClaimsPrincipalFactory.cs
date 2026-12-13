using Gbook.Domain.Entities;
using Gbook.Infrastructure.DbTools;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using System.Security.Claims;


namespace Gbook.Infrastructure.Services
{
    public class CustomClaimsPrincipalFactory : UserClaimsPrincipalFactory<ApplicationUser>
    {
        private readonly RoleManager<ApplicationRole> _roles;

        public CustomClaimsPrincipalFactory(UserManager<ApplicationUser> userManager,
            RoleManager<ApplicationRole> roleManager, IOptions<IdentityOptions> optionsAccessor)
            : base(userManager, optionsAccessor) { _roles = roleManager; }

        public override async Task<ClaimsPrincipal> CreateAsync(ApplicationUser user)
        {
            var principal = await base.CreateAsync(user);
            var identity = (ClaimsIdentity)principal.Identity!;
            var roles = await UserManager.GetRolesAsync(user);
            var developer = roles.Contains("Developer", StringComparer.OrdinalIgnoreCase);
            var allowed = Permissions.GenerateAllPermissions(developer)
                .Select(p => p.PolicyName).ToHashSet(StringComparer.Ordinal);
            var seen = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            // Use actual role membership, never a role-shaped user/role claim.
            foreach (var claim in identity.Claims.Where(c => c.Type == identity.RoleClaimType || c.Type == "role" || c.Type == ClaimTypes.Role).ToList())
                identity.RemoveClaim(claim);
            // Add only effective memberships. A grant from another role stays effective.
            foreach (var name in roles.Distinct(StringComparer.Ordinal))
            {
                var role = await _roles.FindByNameAsync(name);
                if (role == null) continue;
                var claims = await _roles.GetClaimsAsync(role);
                if (ApplicationRole.IsSuspended(name, claims)) continue;
                identity.AddClaim(new Claim(identity.RoleClaimType, name));
                foreach (var grant in claims)
                    if (grant.Type != identity.RoleClaimType && grant.Type != "role" &&
                        grant.Type != ClaimTypes.Role && grant.Type != ApplicationRole.Suspension &&
                        grant.Type != ApplicationRole.PanelRuleClaim && grant.Type != ApplicationRole.MutePanelNotices)
                        identity.AddClaim(grant);
            }
            foreach (var claim in identity.FindAll("Permission").ToList())
                if (!allowed.Contains(claim.Value) || !seen.Add(claim.Value)) identity.RemoveClaim(claim);
            return principal;
        }
    }
}
