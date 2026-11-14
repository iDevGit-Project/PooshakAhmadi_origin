using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models
{
    public class BrandViewModel
    {
        public int Id { get; set; }

        [Display(Name = "نام انتشارات")]
        [Required(ErrorMessage = "وارد کردن {0} الزامی است")]
        [MaxLength(200, ErrorMessage = "{0} نمی‌تواند بیشتر از 200 کاراکتر باشد")]
        public string Title { get; set; }
        public bool IsActive { get; set; }
    }
}
