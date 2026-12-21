using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models.Warehouse
{
    /// <summary>
    /// مدل فرم خروج مدیریتی کالا از انبار.
    ///
    /// این مدل فقط اطلاعات درخواست را دریافت می‌کند.
    ///
    /// عملیات کاهش موجودی و ثبت گردش انبار
    /// از طریق ICentralInventoryService انجام می‌شود.
    /// </summary>
    public sealed class WarehouseStockOutViewModel
    {
        // ==========================================
        // Inventory Identification
        // ==========================================

        [Display(Name = "رکورد موجودی انبار")]
        [Range(
            1,
            int.MaxValue,
            ErrorMessage = "شناسه رکورد موجودی انبار معتبر نیست.")]
        public int WarehouseInventoryId { get; set; }


        // ==========================================
        // Operation Identification
        // ==========================================

        [Display(Name = "شناسه عملیات")]
        public Guid OperationId { get; set; }


        // ==========================================
        // Stock Quantity
        // ==========================================

        [Display(Name = "تعداد خروج کالا")]
        [Range(
            1,
            int.MaxValue,
            ErrorMessage = "تعداد خروج کالا باید بیشتر از صفر باشد.")]
        public int Quantity { get; set; }


        // ==========================================
        // Reference Information
        // ==========================================

        [Display(Name = "شماره سند خروج کالا")]
        [StringLength(
            150,
            ErrorMessage = "شماره سند نمی‌تواند بیشتر از ۱۵۰ کاراکتر باشد.")]
#nullable enable annotations
        public string? ReferenceNumber { get; set; }
#nullable restore annotations


        // ==========================================
        // Optimistic Concurrency
        // ==========================================

        [Required(
            ErrorMessage = "نسخه رکورد موجودی الزامی است.")]
        [Display(Name = "نسخه رکورد موجودی")]
        public string ExpectedRowVersion { get; set; }
            = string.Empty;


        // ==========================================
        // Additional Information
        // ==========================================

        [Required(ErrorMessage = "ثبت علت خروج کالا الزامی است.")]
        [Display(Name = "شرح خروج کالا")]
        [StringLength(
            2000,
            ErrorMessage = "شرح خروج کالا نمی‌تواند بیشتر از ۲۰۰۰ کاراکتر باشد.")]
#nullable enable annotations
        public string? Description { get; set; }
#nullable restore annotations


        [Display(Name = "یادداشت داخلی")]
        [StringLength(
            2000,
            ErrorMessage = "یادداشت داخلی نمی‌تواند بیشتر از ۲۰۰۰ کاراکتر باشد.")]
#nullable enable annotations
        public string? InternalNotes { get; set; }
#nullable restore annotations
    }
}
