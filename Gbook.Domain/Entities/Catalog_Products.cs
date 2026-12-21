using PooshakAhmadi.Domain.Entities;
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
        // ==========================================
        // Basic Information
        // ==========================================

        // عنوان دسته‌بندی
        [Required(ErrorMessage = "عنوان دسته‌بندی الزامی است")]
        [MaxLength(200, ErrorMessage = "عنوان دسته‌بندی نمی‌تواند بیشتر از 200 کاراکتر باشد")]
        public string Title { get; set; } = string.Empty;


        // نام دسته‌بندی - حفظ سازگاری با Gbook
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;


        // آدرس مناسب سئو
        [Required(ErrorMessage = "شناسه آدرس دسته‌بندی الزامی است")]
        [MaxLength(250)]
        public string Slug { get; set; } = string.Empty;


        // توضیحات دسته‌بندی
        [MaxLength(2000)]
#nullable enable annotations
        public string? Description { get; set; }
#nullable restore annotations


        // ==========================================
        // Media
        // ==========================================

        // نام آیکون - ویژگی موجود در Gbook
        [MaxLength(150)]
#nullable enable annotations
        public string? IconName { get; set; }
#nullable restore annotations


        // تصویر دسته‌بندی
        [MaxLength(500)]
#nullable enable annotations
        public string? ImageUrl { get; set; }
#nullable restore annotations


        // ==========================================
        // Display Settings
        // ==========================================

        // ترتیب نمایش در فروشگاه
        public int DisplayOrder { get; set; } = 0;


        // ==========================================
        // Parent Category
        // ==========================================

        /*
         * این ویژگی در مدل قبلی وجود داشته است.
         *
         * برای حفظ سازگاری فعلاً نگهداری می‌شود.
         *
         * در مرحله Fluent API مشخص می‌کنیم
         * آیا باید به‌عنوان ستون مستقل باقی بماند.
         */
        public int? ParentId { get; set; }


        // کلید خارجی دسته‌بندی والد
        public int? ParentCategoryId { get; set; }


        // دسته‌بندی والد
#nullable enable annotations
        public Category? ParentCategory { get; set; }
#nullable restore annotations


        // زیردسته‌ها
        public ICollection<Category> SubCategories { get; set; }= new List<Category>();


        // ==========================================
        // Product Relations
        // ==========================================

        // ارتباط فعلی محصولات با دسته‌بندی
        public ICollection<Product> Products { get; set; }= new List<Product>();
    }

    public class Brand : BaseEntity
    {
        // ==========================================
        // Basic Information
        // ==========================================

        // نام برند
        [Required(ErrorMessage = "وارد کردن نام برند الزامی است")]
        [MaxLength(200, ErrorMessage = "نام برند نمی‌تواند بیشتر از 200 کاراکتر باشد")]
        public string Title { get; set; } = string.Empty;


        // آدرس مناسب سئو
        [MaxLength(250)]
#nullable enable annotations
        public string? Slug { get; set; }
#nullable restore annotations


        // توضیحات برند
        [MaxLength(2000)]
#nullable enable annotations
        public string? Description { get; set; }
#nullable restore annotations


        // ==========================================
        // Media
        // ==========================================

        // لوگوی برند
        [MaxLength(500)]
#nullable enable annotations
        public string? LogoUrl { get; set; }
#nullable restore annotations


        // ==========================================
        // Display Settings
        // ==========================================

        // ترتیب نمایش برند
        public int DisplayOrder { get; set; } = 0;


        // ==========================================
        // Product Relations
        // ==========================================

        // محصولات مرتبط با برند
        public ICollection<Product> Products { get; set; }
            = new List<Product>();
    }

    public class Author : BaseEntity// نویسنده / مترجم
    {
        public string FullName { get; set; }

        // رابطه چند به چند با محصول (یک کتاب می‌تواند چند نویسنده داشته باشد)
        public ICollection<ProductAuthor> ProductAuthors { get; set; }
    }

    public class Product : BaseEntity
    {
        public bool RetailSaleEnabled { get; set; } = true;
        public int? WholesaleMinimumQuantity { get; set; }

        // ==========================================
        // Basic Information
        // ==========================================

        [Required(ErrorMessage = "عنوان محصول الزامی است")]
        [MaxLength(300)]
        public string Title { get; set; } = string.Empty;


        [Required(ErrorMessage = "شناسه آدرس محصول الزامی است")]
        [MaxLength(300)]
        public string Slug { get; set; } = string.Empty;


        public string Description { get; set; } = string.Empty;


        [MaxLength(1000)]
        public string ShortDescription { get; set; } = string.Empty;


        // کد اصلی محصول
        [MaxLength(100)]
#nullable enable annotations
        public string? ProductCode { get; set; }
#nullable restore annotations


        // ==========================================
        // Pricing - Legacy Compatibility
        // ==========================================

        // قیمت پایه محصول
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }


        // قیمت تخفیف‌خورده پایه
        [Column(TypeName = "decimal(18,2)")]
        public decimal? DiscountedPrice { get; set; }


        // ==========================================
        // Inventory - Legacy Compatibility
        // ==========================================

        // موجودی مدل قدیمی
        public int Stock { get; set; }


        // ==========================================
        // Product Configuration
        // ==========================================

        // محصول دارای تنوع است؟
        public bool HasVariants { get; set; } = false;


        // محصول ویژه
        public bool IsFeatured { get; set; } = false;


        // محصول جدید
        public bool IsNewArrival { get; set; } = false;


        // ترتیب نمایش
        public int DisplayOrder { get; set; } = 0;


        // ==========================================
        // Media
        // ==========================================

        [MaxLength(500)]
        public string ImageUrl { get; set; } = string.Empty;


        // ==========================================
        // SEO
        // ==========================================

        [MaxLength(200)]
#nullable enable annotations
        public string? MetaTitle { get; set; }
#nullable restore annotations


        [MaxLength(320)]
#nullable enable annotations
        public string? MetaDescription { get; set; }
#nullable restore annotations


        [MaxLength(500)]
#nullable enable annotations
        public string? MetaKeywords { get; set; }
#nullable restore annotations


        // ==========================================
        // Legacy Gbook Properties
        // ==========================================

        // حفظ سازگاری با سرویس‌های قدیمی
        public string TableOfContents { get; set; } = string.Empty;


        public bool IsDigital { get; set; } = false;


#nullable enable annotations
        public string? FileUrl { get; set; }
#nullable restore annotations


        // ==========================================
        // Brand Relations
        // ==========================================

        public int BrandId { get; set; }


        public Brand Brand { get; set; } = null!;


        // ==========================================
        // Category Relations
        // ==========================================

        public int CategoryId { get; set; }


        public Category Category { get; set; } = null!;


        // ==========================================
        // Special Offer
        // ==========================================

#nullable enable annotations
        public SpecialOffer? SpecialOffer { get; set; }
#nullable restore annotations


        // ==========================================
        // Product Features
        // ==========================================

        public ICollection<ProductFeature> ProductFeatures { get; set; }
            = new List<ProductFeature>();


        // ==========================================
        // Product Images
        // ==========================================

        public ICollection<ProductImage> ProductImages { get; set; }
            = new List<ProductImage>();


        // ==========================================
        // Product Reviews
        // ==========================================

        public ICollection<ProductReview> ProductReviews { get; set; }
            = new List<ProductReview>();


        // ==========================================
        // Product Variants
        // ==========================================

        public ICollection<ProductVariant> ProductVariants { get; set; }
            = new List<ProductVariant>();

        // ==========================================
        // Dynamic Product Attribute Assignments
        // ==========================================

        public ICollection<ProductAttributeAssignment>
            ProductAttributeAssignments
        { get; set; }
            = new List<ProductAttributeAssignment>();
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
#nullable enable annotations
        public string? FileSize { get; set; }
#nullable restore annotations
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
