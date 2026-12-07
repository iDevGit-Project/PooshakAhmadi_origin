using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models
{
    public class BrandViewModel
    {
        // ==========================================
        // D.14.9-B.1.3.1
        // Secure Brand Form Validation
        // ==========================================

        [Range(
            0,
            int.MaxValue,
            ErrorMessage = "شناسه برند معتبر نیست.")]
        public int Id { get; set; }


        // ==========================================
        // Brand Title
        // ==========================================

        [Display(Name = "عنوان برند")]

        [Required(
            ErrorMessage = "وارد کردن {0} الزامی است.")]

        [MaxLength(
            200,
            ErrorMessage = "{0} نمی‌تواند بیشتر از ۲۰۰ کاراکتر باشد.")]

        public string Title { get; set; } = string.Empty;


        // ==========================================
        // Brand Publication Status
        // ==========================================

        [Display(Name = "وضعیت فعالیت")]
        public bool IsActive { get; set; }
    }
}
