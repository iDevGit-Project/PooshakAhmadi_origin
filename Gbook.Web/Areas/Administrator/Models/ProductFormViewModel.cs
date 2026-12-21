using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models
{
    public class ProductFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "وارد کردن عنوان الزامی است")]
        public string Title { get; set; }

        [Required(ErrorMessage = "وارد کردن Slug الزامی است")]
        public string Slug { get; set; }

        public string Description { get; set; }
        public string ShortDescription { get; set; }

        [Display(Name = "فهرست مطالب")]
        public string TableOfContents { get; set; }

        [Required(ErrorMessage = "وارد کردن قیمت الزامی است")]
        public decimal Price { get; set; }

        // --- فیلدهای مربوط به محصولات دیجیتال ---
        [Display(Name = "محصول دیجیتال (دانلودی) است؟")]
        public bool IsDigital { get; set; }

        [Display(Name = "فایل محصول دانلودی")]
        // برای آپلود فایل جدید
#nullable enable annotations
        public IFormFile? ProductFile { get; set; }
#nullable restore annotations
        // فیلد آپلود تصویر
        public IFormFile ImageFile { get; set; }

        // برای نگهداری آدرس فایل در حالت ویرایش
#nullable enable annotations
        public string? CurrentFileUrl { get; set; }
#nullable restore annotations

        public decimal? DiscountedPrice { get; set; }

        [Required(ErrorMessage = "وارد کردن موجودی الزامی است")]
        public int Stock { get; set; }

        public bool IsActive { get; set; } = true;


        // برای نگهداری آدرس تصویر فعلی در حالت ویرایش
        public string CurrentImageUrl { get; set; }

        // نکته مهم: اگر قرار است کاربر با "چک‌باکس" چند دسته‌بندی انتخاب کند، 
        // باید به جای CategoryId از یک لیست استفاده کنید و در دیتابیس هم رابطه چند به چند (ProductCategory) داشته باشید.
        // اگر فقط یک دسته انتخاب می‌شود (با ظاهر چک‌باکس یا رادیوباتن)، همان CategoryId قبلی را نگه دارید.
        public List<int> SelectedCategoryIds { get; set; }

        // --- روابط ---

        [Required(ErrorMessage = "انتخاب دسته‌بندی الزامی است")]
        public int CategoryId { get; set; }

        // برای نمایش لیست کشویی دسته‌بندی‌ها در ویو
        public IEnumerable<SelectListItem> Categories { get; set; } = new List<SelectListItem>();

        [Required(ErrorMessage = "انتخاب برند الزامی است")]
        public int BrandId { get; set; }
        public IEnumerable<SelectListItem> Brands { get; set; } = new List<SelectListItem>(); // برای دراپ‌داون برندها
    }
}
