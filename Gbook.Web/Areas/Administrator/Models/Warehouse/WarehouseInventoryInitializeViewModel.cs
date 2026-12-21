using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models.Warehouse
{
    /// <summary>
    /// مدل فرم اتصال یک تنوع محصول (SKU) به انبار.
    /// این عملیات فقط رکورد موجودی صفر ایجاد می‌کند.
    /// </summary>
    public sealed class WarehouseInventoryInitializeViewModel : IValidatableObject
    {
        // ==========================================
        // Warehouse & Product Identification
        // ==========================================

        [Display(Name = "انبار مقصد")]
        [Range(
            1,
            int.MaxValue,
            ErrorMessage = "انتخاب انبار معتبر الزامی است.")]
        public int WarehouseId { get; set; }


        [Display(Name = "تنوع محصول (SKU)")]
        [Range(
            1,
            int.MaxValue,
            ErrorMessage = "انتخاب SKU معتبر الزامی است.")]
        public int ProductVariantId { get; set; }


        // ==========================================
        // Inventory Thresholds
        // ==========================================

        [Display(Name = "حداقل موجودی مطلوب")]
        [Range(
            0,
            int.MaxValue,
            ErrorMessage = "حداقل موجودی نمی‌تواند منفی باشد.")]
        public int MinimumStock { get; set; } = 0;


        [Display(Name = "حداکثر موجودی مطلوب")]
        [Range(
            0,
            int.MaxValue,
            ErrorMessage = "حداکثر موجودی نمی‌تواند منفی باشد.")]
        public int? MaximumStock { get; set; }


        [Display(Name = "آستانه هشدار کاهش موجودی")]
        [Range(
            0,
            int.MaxValue,
            ErrorMessage = "آستانه هشدار موجودی نامعتبر است.")]
        public int LowStockThreshold { get; set; } = 5;


        [Display(Name = "نقطه سفارش مجدد")]
        [Range(
            0,
            int.MaxValue,
            ErrorMessage = "نقطه سفارش مجدد نامعتبر است.")]
        public int ReorderPoint { get; set; } = 5;


        [Display(Name = "تعداد پیشنهادی سفارش مجدد")]
        [Range(
            0,
            int.MaxValue,
            ErrorMessage = "تعداد سفارش مجدد نامعتبر است.")]
        public int ReorderQuantity { get; set; } = 0;


        // ==========================================
        // Sales Permissions
        // ==========================================

        [Display(Name = "امکان فروش اینترنتی")]
        public bool AllowOnlineSales { get; set; } = true;


        [Display(Name = "امکان فروش حضوری")]
        public bool AllowInStoreSales { get; set; } = true;


        [Display(Name = "امکان رزرو موجودی")]
        public bool AllowReservation { get; set; } = true;


        [Display(Name = "فعال‌سازی هشدار موجودی")]
        public bool EnableStockAlerts { get; set; } = true;


        // ==========================================
        // Additional Information
        // ==========================================

        [Display(Name = "یادداشت داخلی")]
        [StringLength(
            2000,
            ErrorMessage = "یادداشت داخلی نمی‌تواند بیشتر از ۲۰۰۰ کاراکتر باشد.")]
#nullable enable annotations
        public string? InternalNotes { get; set; }
#nullable restore annotations


        // ==========================================
        // Cross-Field Validation
        // ==========================================

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            // حداکثر موجودی نباید از حداقل موجودی کمتر باشد.
            if (MaximumStock.HasValue &&
                MaximumStock.Value < MinimumStock)
            {
                yield return new ValidationResult(
                    "حداکثر موجودی نمی‌تواند کمتر از حداقل موجودی باشد.",
                    new[]
                    {
                        nameof(MaximumStock),
                        nameof(MinimumStock)
                    });
            }

            // نقطه سفارش مجدد نباید از حداکثر تعریف‌شده بیشتر باشد.
            if (MaximumStock.HasValue &&
                ReorderPoint > MaximumStock.Value)
            {
                yield return new ValidationResult(
                    "نقطه سفارش مجدد نمی‌تواند بیشتر از حداکثر موجودی باشد.",
                    new[]
                    {
                        nameof(ReorderPoint),
                        nameof(MaximumStock)
                    });
            }

            // حداقل موجودی نیز باید در محدوده حداکثر باشد.
            if (MaximumStock.HasValue &&
                MinimumStock > MaximumStock.Value)
            {
                // این وضعیت در شرط اول نیز شناسایی می‌شود؛
                // برای جلوگیری از نمایش خطای تکراری،
                // پیام دیگری تولید نمی‌کنیم.
                yield break;
            }
        }
    }
}