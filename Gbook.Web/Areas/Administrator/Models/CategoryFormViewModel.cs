using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models
{
    public class CategoryFormViewModel
    {
        public int Id { get; set; }

        [Display(Name = "نام دسته‌بندی")]
        [Required(ErrorMessage = "لطفا {0} را وارد کنید")]
        [MaxLength(100, ErrorMessage = "{0} نمی‌تواند بیشتر از {1} کاراکتر باشد")]
        public string Name { get; set; }

        [Display(Name = "لینک (Slug)")]
        [Required(ErrorMessage = "لطفا {0} را وارد کنید")]
        [MaxLength(100, ErrorMessage = "{0} نمی‌تواند بیشتر از {1} کاراکتر باشد")]
        public string Slug { get; set; }

        [Display(Name = "دسته پدر")]
        public int? ParentCategoryId { get; set; }

        [ValidateNever]
        public IEnumerable<SelectListItem>? AvailableParentCategories { get; set; }

        [Display(Name = "وضعیت فعالیت")]
        public bool IsActive { get; set; } = true;
    }
}
