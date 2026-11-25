using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models
{
    public class ResetSuperAdminPasswordViewModel
    {
        [Required(ErrorMessage = "رمز عبور فعلی Developer الزامی است.")]
        [DataType(DataType.Password)]
        [Display(Name = "رمز عبور فعلی Developer")]
        public string DeveloperPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "رمز عبور جدید SuperAdmin الزامی است.")]
        [StringLength(
            128,
            MinimumLength = 12,
            ErrorMessage = "رمز عبور جدید باید حداقل ۱۲ کاراکتر داشته باشد.")]
        [DataType(DataType.Password)]
        [Display(Name = "رمز عبور جدید SuperAdmin")]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "تکرار رمز عبور جدید الزامی است.")]
        [Compare(
            nameof(NewPassword),
            ErrorMessage = "رمز عبور جدید و تکرار آن مطابقت ندارند.")]
        [DataType(DataType.Password)]
        [Display(Name = "تکرار رمز عبور جدید")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
