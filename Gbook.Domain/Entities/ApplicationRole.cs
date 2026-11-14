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
        // سازنده‌ها را نگه دارید
        public ApplicationRole() : base() { }
        public ApplicationRole(string roleName) : base(roleName) { }

        [Display(Name = "عنوان نقش")]
        [Required(ErrorMessage = "لطفاً {0} را وارد کنید.")]
        [StringLength(100, ErrorMessage = "{0} باید حداکثر {1} کاراکتر باشد.")]
        public string DisplayName { get; set; }
    }
}
