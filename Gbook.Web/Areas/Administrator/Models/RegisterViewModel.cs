using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models
{
    // کلاس دریافت اطلاعات ثبت‌نام (بدون ایمیل)
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "وارد کردن نام کاربری الزامی است.")]
        public string Username { get; set; }

        [Required(ErrorMessage = "وارد کردن رمز عبور الزامی است.")]
        [MinLength(6, ErrorMessage = "رمز عبور باید حداقل ۶ کاراکتر باشد.")]
        public string Password { get; set; }
    }
}
