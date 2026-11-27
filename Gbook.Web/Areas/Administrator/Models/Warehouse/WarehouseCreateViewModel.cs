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
        public string? Description { get; set; }


        // ==========================================
        // Contact Information
        // ==========================================

        [StringLength(200)]
        [Display(Name = "نام مسئول انبار")]
        public string? ManagerName { get; set; }


        [StringLength(20)]
        [Display(Name = "شماره تماس")]
        public string? PhoneNumber { get; set; }


        [StringLength(20)]
        [Display(Name = "شماره موبایل")]
        public string? MobileNumber { get; set; }


        [StringLength(250)]
        [EmailAddress(ErrorMessage = "آدرس ایمیل معتبر نیست.")]
        [Display(Name = "ایمیل")]
        public string? Email { get; set; }


        // ==========================================
        // Location Information
        // ==========================================

        [Required(ErrorMessage = "نام کشور الزامی است.")]
        [StringLength(100)]
        [Display(Name = "کشور")]
        public string Country { get; set; } = "ایران";


        [StringLength(100)]
        [Display(Name = "استان")]
        public string? Province { get; set; }


        [StringLength(100)]
        [Display(Name = "شهر")]
        public string? City { get; set; }


        [StringLength(1000)]
        [Display(Name = "آدرس")]
        public string? Address { get; set; }


        [StringLength(20)]
        [Display(Name = "کد پستی")]
        public string? PostalCode { get; set; }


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
        public string? InternalNotes { get; set; }
    }
}