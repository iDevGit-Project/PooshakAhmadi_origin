using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models
{
    public class CategoryFormViewModel
    {
        [Range(0, int.MaxValue, ErrorMessage = "شناسه دسته‌بندی معتبر نیست.")]
        public int Id { get; set; }

        [Display(Name = "نام دسته‌بندی")]
        [Required(ErrorMessage = "لطفاً {0} را وارد کنید.")]
        [MaxLength(100, ErrorMessage = "نام دسته‌بندی نمی‌تواند بیشتر از ۱۰۰ کاراکتر باشد.")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "لینک (Slug)")]
        [Required(ErrorMessage = "لطفاً {0} را وارد کنید.")]
        [MaxLength(100, ErrorMessage = "لینک دسته‌بندی نمی‌تواند بیشتر از ۱۰۰ کاراکتر باشد.")]
        public string Slug { get; set; } = string.Empty;

        [Display(Name = "دسته‌بندی والد")]
        [Range(1, int.MaxValue, ErrorMessage = "شناسه دسته‌بندی والد معتبر نیست.")]
        public int? ParentCategoryId { get; set; }

        [ValidateNever]
#nullable enable annotations
        public IEnumerable<SelectListItem>? AvailableParentCategories { get; set; }
#nullable restore annotations

        [Display(Name = "وضعیت فعالیت")]
        public bool IsActive { get; set; } = true;
    }
}
