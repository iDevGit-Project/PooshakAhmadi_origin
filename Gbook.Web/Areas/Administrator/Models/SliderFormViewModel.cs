using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models
{
    public class SliderFormViewModel
    {
        public int Id { get; set; }

        [Display(Name = "تصویر اسلایدر")]
        //[Required(ErrorMessage = "لطفا {0} را انتخاب کنید.")]
        public IFormFile ImageFile { get; set; }

        // برای نمایش تصویر فعلی در فرم ویرایش
        public string? CurrentImageUrl { get; set; }

        [Display(Name = "لینک مقصد")]
        [Url(ErrorMessage = "{0} وارد شده معتبر نیست.")]
        public string? LinkUrl { get; set; }

        [Display(Name = "ترتیب نمایش")]
        [Required(ErrorMessage = "لطفا {0} را وارد کنید.")]
        [Range(1, int.MaxValue, ErrorMessage = "مقدار {0} باید بزرگتر از صفر باشد.")]
        public int SortOrder { get; set; }

        [Display(Name = "وضعیت فعالیت")]
        public bool IsActive { get; set; } = true;

        // متد جدید برای اعتبارسنجی سفارشی
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            // اگر در حالت "ایجاد" هستیم (Id=0) و فایلی آپلود نشده باشد
            if (Id == 0 && ImageFile == null)
            {
                // یک خطای اعتبارسنجی برای فیلد ImageFile ایجاد کن
                yield return new ValidationResult(
                    "لطفاً تصویر اسلایدر را انتخاب کنید.", // متن خطا
                    new[] { nameof(ImageFile) } // نام property که خطا به آن تعلق دارد
                );
            }
        }
    }
}
