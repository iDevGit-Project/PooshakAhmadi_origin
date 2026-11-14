using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models
{
    public class UpdateProfileViewModel
    {
        [Required(ErrorMessage = "وارد کردن نام الزامی است.")]
        [Display(Name = "نام")]
        [StringLength(50)]
        public string FirstName { get; set; }

        [Required(ErrorMessage = "وارد کردن نام خانوادگی الزامی است.")]
        [Display(Name = "نام خانوادگی")]
        [StringLength(50)]
        public string LastName { get; set; }

        [Required(ErrorMessage = "وارد کردن ایمیل الزامی است.")]
        [EmailAddress(ErrorMessage = "لطفاً یک ایمیل معتبر وارد کنید.")]
        [Display(Name = "ایمیل")]
        public string Email { get; set; }
    }
}
