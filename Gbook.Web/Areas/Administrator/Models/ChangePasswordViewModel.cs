using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models
{
    public class ChangePasswordViewModel
    {
        [Required(ErrorMessage = "رمز عبور فعلی الزامی است.")]
        [DataType(DataType.Password)]
        [Display(Name = "رمز عبور فعلی")]
        public string CurrentPassword { get; set; } = string.Empty;


        [Required(ErrorMessage = "رمز عبور جدید الزامی است.")]
        [StringLength(
            128,
            MinimumLength = 12,
            ErrorMessage = "رمز عبور جدید باید حداقل ۱۲ کاراکتر داشته باشد.")]
        [DataType(DataType.Password)]
        [Display(Name = "رمز عبور جدید")]
        public string NewPassword { get; set; } = string.Empty;


        [Required(ErrorMessage = "تکرار رمز عبور جدید الزامی است.")]
        [DataType(DataType.Password)]
        [Compare(
            nameof(NewPassword),
            ErrorMessage = "رمز عبور جدید و تکرار آن یکسان نیستند.")]
        [Display(Name = "تکرار رمز عبور جدید")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

}
