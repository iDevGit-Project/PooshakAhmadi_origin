using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models
{
    public class VerifyCodeViewModel
    {
        [Required]
        public string UserId { get; set; }

        [Display(Name = "کد تایید")]
        [Required(ErrorMessage = "لطفاً {0} را وارد کنید.")]
        public string Code { get; set; }

        public bool RememberMe { get; set; }
    }
}
