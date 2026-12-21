using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models.Warehouse
{
    public sealed class WarehouseCreateViewModel
    {
        // ==========================================
        // Basic Information
        // ==========================================

        [Required(ErrorMessage = "کد انبار الزامی است.")]
        [StringLength(
            50,
            ErrorMessage = "کد انبار نمی‌تواند بیشتر از ۵۰ کاراکتر باشد.")]
        [Display(Name = "کد انبار")]
        public string Code { get; set; } = string.Empty;


        [Required(ErrorMessage = "نام انبار الزامی است.")]
        [StringLength(
            200,
            ErrorMessage = "نام انبار نمی‌تواند بیشتر از ۲۰۰ کاراکتر باشد.")]
        [Display(Name = "نام انبار")]
        public string Title { get; set; } = string.Empty;


        [StringLength(2000)]
        [Display(Name = "توضیحات")]
#nullable enable annotations
        public string? Description { get; set; }
#nullable restore annotations


        // ==========================================
        // Contact Information
        // ==========================================

        [StringLength(200)]
        [Display(Name = "نام مسئول انبار")]
#nullable enable annotations
        public string? ManagerName { get; set; }
#nullable restore annotations


        [StringLength(20)]
        [Display(Name = "شماره تماس")]
#nullable enable annotations
        public string? PhoneNumber { get; set; }
#nullable restore annotations


        [StringLength(20)]
        [Display(Name = "شماره موبایل")]
#nullable enable annotations
        public string? MobileNumber { get; set; }
#nullable restore annotations


        [StringLength(250)]
        [EmailAddress(ErrorMessage = "آدرس ایمیل معتبر نیست.")]
        [Display(Name = "ایمیل")]
#nullable enable annotations
        public string? Email { get; set; }
#nullable restore annotations


        // ==========================================
        // Location Information
        // ==========================================

        [Required(ErrorMessage = "نام کشور الزامی است.")]
        [StringLength(100)]
        [Display(Name = "کشور")]
        public string Country { get; set; } = "ایران";


        [StringLength(100)]
        [Display(Name = "استان")]
#nullable enable annotations
        public string? Province { get; set; }
#nullable restore annotations


        [StringLength(100)]
        [Display(Name = "شهر")]
#nullable enable annotations
        public string? City { get; set; }
#nullable restore annotations


        [StringLength(1000)]
        [Display(Name = "آدرس")]
#nullable enable annotations
        public string? Address { get; set; }
#nullable restore annotations


        [StringLength(20)]
        [Display(Name = "کد پستی")]
#nullable enable annotations
        public string? PostalCode { get; set; }
#nullable restore annotations


        // ==========================================
        // Operational Configuration
        // ==========================================

        [Range(
            1,
            int.MaxValue,
            ErrorMessage = "اولویت تأمین سفارش باید بیشتر از صفر باشد.")]
        [Display(Name = "اولویت تأمین سفارش")]
        public int FulfillmentPriority { get; set; } = 100;


        [Range(
            0,
            int.MaxValue,
            ErrorMessage = "ترتیب نمایش نامعتبر است.")]
        [Display(Name = "ترتیب نمایش")]
        public int DisplayOrder { get; set; } = 0;


        // ==========================================
        // Sales Configuration
        // ==========================================

        [Display(Name = "امکان فروش اینترنتی")]
        public bool AllowOnlineSales { get; set; } = true;


        [Display(Name = "امکان فروش حضوری")]
        public bool AllowInStoreSales { get; set; } = true;


        // ==========================================
        // Inventory Permissions
        // ==========================================

        [Display(Name = "امکان ورود کالا")]
        public bool AllowStockIn { get; set; } = true;


        [Display(Name = "امکان خروج کالا")]
        public bool AllowStockOut { get; set; } = true;


        [Display(Name = "امکان رزرو موجودی")]
        public bool AllowReservation { get; set; } = true;


        [Display(Name = "امکان انتقال کالا از انبار")]
        public bool AllowTransferOut { get; set; } = true;


        [Display(Name = "امکان دریافت کالا از انبارهای دیگر")]
        public bool AllowTransferIn { get; set; } = true;


        [Display(Name = "امکان دریافت مرجوعی")]
        public bool AllowReturns { get; set; } = true;


        [Display(Name = "امکان اصلاح موجودی")]
        public bool AllowStockAdjustment { get; set; } = true;


        // ==========================================
        // Additional Information
        // ==========================================

        [StringLength(2000)]
        [Display(Name = "یادداشت داخلی")]
#nullable enable annotations
        public string? InternalNotes { get; set; }
#nullable restore annotations
    }
}