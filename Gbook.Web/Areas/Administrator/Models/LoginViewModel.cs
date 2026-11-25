using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models
{
    // ==========================================
    // Administrative Login ViewModel
    // Username + Password Authentication
    // ==========================================

    public class LoginViewModel
    {
        [Required(ErrorMessage = "لطفاً نام کاربری خود را وارد کنید.")]
        [StringLength(
            256,
            ErrorMessage = "نام کاربری نمی‌تواند بیشتر از ۲۵۶ کاراکتر باشد.")]
        [Display(Name = "نام کاربری")]
        public string? Username { get; set; }

        [Required(ErrorMessage = "لطفاً رمز عبور خود را وارد کنید.")]
        [DataType(DataType.Password)]
        [Display(Name = "رمز عبور")]
        public string? Password { get; set; }

        [Display(Name = "مرا به خاطر بسپار")]
        public bool RememberMe { get; set; }
    }

    // ==========================================
    // Two-Factor Authentication ViewModel
    // Reserved for Future Development
    // ==========================================

    public class LoginWith2faViewModel
    {
        [Required(ErrorMessage = "کد تأیید الزامی است.")]
        [StringLength(
            6,
            ErrorMessage = "کد تأیید باید {1} رقم باشد.",
            MinimumLength = 6)]
        [DataType(DataType.Text)]
        [Display(Name = "کد تأیید")]
        public string? TwoFactorCode { get; set; }

        public bool RememberMe { get; set; }

        public string? ReturnUrl { get; set; }
    }
}
