using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Domain.Entities
{
    //۲. بخش کاتالوگ و محصولات (Catalog & Products)
    public class Category : BaseEntity
    {
        public string Title { get; set; }
        public string? IconName { get; set; } // برای آیکون‌های سکشن دسته‌بندی
        public string Name { get; set; }
        public string Slug { get; set; }
        public int? ParentId { get; set; }
        // کلید خارجی برای دسته پدر
        public int? ParentCategoryId { get; set; }

        //public Category Parent { get; set; }
        public Category ParentCategory { get; set; }
        public ICollection<Category> SubCategories { get; set; }

        // رابطه یک به چند (یک دسته، چندین محصول)
        public ICollection<Product> Products { get; set; }
    }

    public class Brand : BaseEntity // نقش انتشارات را بازی می‌کند
    {
        public Brand()
        {
            // مقداردهی اولیه برای جلوگیری از خطای Null
            Products = new HashSet<Product>();
        }

        [Required(ErrorMessage = "وارد کردن نام انتشارات الزامی است")]
        [MaxLength(200, ErrorMessage = "نام انتشارات نمی‌تواند بیشتر از 200 کاراکتر باشد")]
        public string Title { get; set; }

        public ICollection<Product> Products { get; set; }
    }

    public class Author : BaseEntity// نویسنده / مترجم
    {
        public string FullName { get; set; }

        // رابطه چند به چند با محصول (یک کتاب می‌تواند چند نویسنده داشته باشد)
        public ICollection<ProductAuthor> ProductAuthors { get; set; }
    }

    public class Product : BaseEntity
    {
        // --- اطلاعات پایه ---
        public string Title { get; set; }       // عنوان کتاب
        public string Slug { get; set; }        // برای سئو و URL (مثال: harry-potter-book)
        public string Description { get; set; } // توضیحات کامل کتاب
        public string ShortDescription { get; set; } // چکیده یا توضیح کوتاه
        public string TableOfContents { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }      // قیمت اصلی

        [Column(TypeName = "decimal(18,2)")]
        public decimal? DiscountedPrice { get; set; } // قیمت با تخفیف (در صورت وجود)

        public int Stock { get; set; }          // موجودی انبار
        public bool IsActive { get; set; } = true; // وضعیت نمایش در سایت

        // --- رسانه ---
        public string ImageUrl { get; set; }    // تصویر روی جلد کتاب

        // --- ویژگی‌های جدید برای محصولات دانلودی ---
        public bool IsDigital { get; set; } = false; // تشخیص محصول فیزیکی از دانلودی
        public string? FileUrl { get; set; }         // مسیر فایل برای دانلود (در صورت دیجیتال بودن)

        // رابطه یک به چند با برند (ناشر / برند لوازم التحریر / تولیدکننده محتوا)
        public int BrandId { get; set; }
        public Brand Brand { get; set; }

        // --- روابط (Relations) ---
        // رابطه یک به چند با دسته‌بندی (هر کتاب در یک دسته اصلی قرار می‌گیرد)
        public int CategoryId { get; set; }
        public Category Category { get; set; }

        // 2. اضافه کردن این خط برای رفع خطای 9 (رابطه یک به یک با پیشنهاد شگفت‌انگیز)
        public SpecialOffer SpecialOffer { get; set; }

        // این خط را اضافه کنید تا EF Core رابطه را تشخیص دهد
        public ICollection<ProductFeature> ProductFeatures { get; set; } = new List<ProductFeature>();

    }

    public class ProductFeature : BaseEntity
    {
        [Required(ErrorMessage = "فیلد محصول الزامی است")]
        public int ProductId { get; set; } // کلید خارجی

        [Required(ErrorMessage = "عنوان ویژگی الزامی است")]
        [MaxLength(150, ErrorMessage = "عنوان ویژگی نمی‌تواند بیشتر از 150 کاراکتر باشد")]
        public string Title { get; set; }

        [Required(ErrorMessage = "مقدار ویژگی الزامی است")]
        [MaxLength(500, ErrorMessage = "مقدار ویژگی نمی‌تواند بیشتر از 500 کاراکتر باشد")]
        public string Value { get; set; }

        // (اختیاری) برای مرتب‌سازی ویژگی‌ها در زمان نمایش
        public int DisplayOrder { get; set; } = 0;

        // --- Navigation Properties ---

        [ForeignKey("ProductId")]
        public Product Product { get; set; }
    }

    // جدول واسط برای رابطه چند به چند کتاب و نویسنده
    public class ProductAuthor : BaseEntity
    {
        public int ProductId { get; set; }
        public Product Product { get; set; }

        public int AuthorId { get; set; }
        public Author Author { get; set; }
    }

    public class ProductImage : BaseEntity
    {
        public int ProductId { get; set; }

        [Display(Name = "نام تصویر")]
        [Required(ErrorMessage = "لطفا {0} را وارد کنید")]
        [MaxLength(200, ErrorMessage = "{0} نمی تواند بیشتر از {1} کاراکتر باشد")]
        public string ImageName { get; set; }

        // فیلد جدید اضافه شده برای نگهداری آدرس تصویر
        public string ImageUrl { get; set; }

        [Display(Name = "تصویر اصلی")]
        public bool IsMain { get; set; } = false;

        [Display(Name = "ترتیب نمایش")]
        public int DisplayOrder { get; set; } = 0;

        // در صورت تمایل به ذخیره سایز فایل برای نمایش در دیتاتیبل
        [Display(Name = "حجم فایل")]
        [MaxLength(50)]
        public string? FileSize { get; set; }
        public Product Product { get; set; }
    }

    public class ProductReview : BaseEntity
    {
        public int Rating { get; set; } // بین 1 تا 5
        public string Comment { get; set; }
        public DateTime CreateDate { get; set; }

        public int ProductId { get; set; }
        public Product Product { get; set; }

        public int UserId { get; set; }
        public ApplicationUser User { get; set; }
    }

    public class SpecialOffer : BaseEntity
    {
        public decimal SpecialPrice { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        public int ProductId { get; set; }
        public Product Product { get; set; }
    }
}
