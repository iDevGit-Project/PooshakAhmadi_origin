using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models
{
    public class VerifyViewModel
    {
        [Required(ErrorMessage = "وارد کردن کد تایید الزامی است.")]
        [StringLength(6, MinimumLength = 6, ErrorMessage = "کد تایید باید دقیقاً ۶ رقم باشد.")]
        [Display(Name = "کد تایید")]
        public string Code { get; set; } = string.Empty;

#nullable enable annotations
        public string? ReturnUrl { get; set; }
#nullable restore annotations

        public bool RememberMe { get; set; }
    }
}
