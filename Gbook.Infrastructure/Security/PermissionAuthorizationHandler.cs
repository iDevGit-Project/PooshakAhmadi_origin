using Gbook.Domain.Entities;
using Gbook.Infrastructure.DbTools;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Infrastructure.Security
{
    public class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
    {
        private static readonly HashSet<string> Known = Permissions.GenerateAllPermissions(true)
            .Select(x => x.PolicyName).ToHashSet(StringComparer.Ordinal);
        private static readonly HashSet<string> Ordinary = Permissions.GenerateAllPermissions(false)
            .Select(x => x.PolicyName).ToHashSet(StringComparer.Ordinal);
        private readonly UserManager<ApplicationUser> _users;
        private readonly RoleManager<ApplicationRole> _roles;
        private readonly Dictionary<int, (bool Developer, HashSet<string> Permissions)> _current = new();

        public PermissionAuthorizationHandler(UserManager<ApplicationUser> users,
            RoleManager<ApplicationRole> roles)
        {
            _users = users;
            _roles = roles;
        }

        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context,
            PermissionRequirement requirement)
        {
            if (context.User.Identity?.IsAuthenticated != true || !Known.Contains(requirement.Permission))
                return;

            // The handler is scoped. A snapshot is reused only during this request.
            if (!int.TryParse(_users.GetUserId(context.User), out var id) || id <= 0)
                return;

            if (!_current.TryGetValue(id, out var snapshot))
            {
                var user = await _users.FindByIdAsync(id.ToString());
                if (user == null || !user.IsActive) return;
                var roleNames = await _users.GetRolesAsync(user);
                var developer = roleNames.Contains("Developer", StringComparer.OrdinalIgnoreCase);
                var granted = new HashSet<string>(StringComparer.Ordinal);
                if (!developer)
                {
                    foreach (var claim in await _users.GetClaimsAsync(user))
                        if (claim.Type == "Permission" && Ordinary.Contains(claim.Value)) granted.Add(claim.Value);
                    foreach (var name in roleNames)
                    {
                        var role = await _roles.FindByNameAsync(name);
                        if (role == null) continue;
                        var grants = await _roles.GetClaimsAsync(role);
                        if (ApplicationRole.IsSuspended(name, grants)) continue;
                        foreach (var claim in grants)
                            if (claim.Type == "Permission" && Ordinary.Contains(claim.Value)) granted.Add(claim.Value);
                    }
                }
                snapshot = (developer, granted);
                _current[id] = snapshot;
            }

            if (snapshot.Developer && context.User.IsInRole("Developer"))
            {
                context.Succeed(requirement);
                return;
            }
            // Require both a currently granted permission and the authenticated principal's claim.
            if (Ordinary.Contains(requirement.Permission) && snapshot.Permissions.Contains(requirement.Permission)
                && context.User.HasClaim("Permission", requirement.Permission))
                context.Succeed(requirement);
        }
    }
}
