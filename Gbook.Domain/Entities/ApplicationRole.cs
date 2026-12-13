using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Domain.Entities
{
    public class ApplicationRole : IdentityRole<int>
    {
        // Stored separately from Permission claims. Membership and grants remain intact.
        public const string PanelRuleClaim = "PooshakAhmadi.PanelRule";
        public const string Suspension = "PooshakAhmadi.RoleSuspended";
        public const string MutePanelNotices = "PooshakAhmadi.MutePanelNotices";

        public static bool IsSystem(string name) =>
            string.IsNullOrWhiteSpace(name) ||
            new[] { Gbook.Domain.Common.SystemRoles.Developer, Gbook.Domain.Common.SystemRoles.SuperAdmin,
                Gbook.Domain.Common.SystemRoles.Admin, Gbook.Domain.Common.SystemRoles.Buyer, Gbook.Domain.Common.SystemRoles.User }
                .Contains(name.Trim(), StringComparer.OrdinalIgnoreCase);

        public static bool IsSuspended(string name, IEnumerable<System.Security.Claims.Claim> claims) =>
            !IsSystem(name) && claims.Any(c => c.Type == Suspension && c.Value == "1");

        // سازنده‌ها را نگه دارید
        public ApplicationRole() : base() { }
        public ApplicationRole(string roleName) : base(roleName) { }

        [Display(Name = "عنوان نقش")]
        [Required(ErrorMessage = "لطفاً {0} را وارد کنید.")]
        [StringLength(100, ErrorMessage = "{0} باید حداکثر {1} کاراکتر باشد.")]
        public string DisplayName { get; set; }
    }
}
