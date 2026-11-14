using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models
{
    // کلاس دریافت اطلاعات ورود
    public class LoginViewModel
    {
        [Required(ErrorMessage = "لطفا شماره موبایل خود را وارد کنید.")]
        [Display(Name = "شماره موبایل")]
        [RegularExpression(@"^09\d{9}$", ErrorMessage = "شماره موبایل وارد شده معتبر نیست.")]
        public string? Username { get; set; }

        [Required(ErrorMessage = "لطفا کلمه عبور خود را وارد کنید.")]
        [DataType(DataType.Password)]
        [Display(Name = "کلمه عبور")]
        public string? Password { get; set; }

        [Display(Name = "مرا به خاطر بسپار")]
        public bool RememberMe { get; set; }
    }

    public class LoginWith2faViewModel
    {
        [Required(ErrorMessage = "کد تایید الزامی است.")]
        [StringLength(6, ErrorMessage = "کد تایید باید {1} رقم باشد.", MinimumLength = 6)]
        [DataType(DataType.Text)]
        [Display(Name = "کد تایید")]
        public string? TwoFactorCode { get; set; }

        public bool RememberMe { get; set; }

        public string? ReturnUrl { get; set; }
    }

    //public class LoginViewModel
    //{
    //    [Required(ErrorMessage = "وارد کردن نام کاربری الزامی است.")]
    //    public string Username { get; set; }

    //    [Required(ErrorMessage = "وارد کردن رمز عبور الزامی است.")]
    //    public string Password { get; set; }
    //}
}
