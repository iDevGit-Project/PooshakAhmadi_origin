using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models
{
    public class AdminLoginViewModel
    {
        [Display(Name = "شماره موبایل")]
        [Required(ErrorMessage = "لطفاً {0} را وارد کنید.")]
        [RegularExpression(@"^09\d{9}$", ErrorMessage = "فرمت شماره موبایل نامعتبر است.")]
        public string Mobile { get; set; }

        [Display(Name = "کلمه عبور")]
        [DataType(DataType.Password)]
        public string? Password { get; set; }

        [Display(Name = "مرا به خاطر بسپار")]
        public bool RememberMe { get; set; }

        // فیلدهای کمکی برای ارتباط بین فرم‌ها
        public int UserId { get; set; }
        public string? Code { get; set; }
    }
}
