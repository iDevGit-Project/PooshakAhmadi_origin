using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models.Warehouse
{
    /// <summary>
    /// مدل ورود مجدد کالا به انبار.
    /// ثبت موجودی صرفاً از طریق سرویس مرکزی انجام می‌شود.
    /// </summary>
    public sealed class WarehouseStockInViewModel
    {
        // ==========================================
        // Inventory Identification
        // ==========================================

        [Display(Name = "رکورد موجودی انبار")]
        [Range(
            1,
            int.MaxValue,
            ErrorMessage = "شناسه موجودی انبار معتبر نیست.")]
        public int WarehouseInventoryId { get; set; }


        // ==========================================
        // Operation Identification
        // ==========================================

        [Display(Name = "شناسه عملیات")]
        public Guid OperationId { get; set; }


        // ==========================================
        // Stock Quantity
        // ==========================================

        [Display(Name = "تعداد ورود کالا")]
        [Range(
            1,
            int.MaxValue,
            ErrorMessage = "تعداد ورود کالا باید بیشتر از صفر باشد.")]
        public int Quantity { get; set; }


        // ==========================================
        // Unit Cost
        // ==========================================

        [Display(Name = "بهای تأمین هر واحد (تومان)")]
        [Range(
            typeof(decimal),
            "0.01",
            "9999999999999999.99",
            ParseLimitsInInvariantCulture = true,
            ErrorMessage = "بهای تأمین واردشده معتبر نیست.")]
        public decimal? UnitCost { get; set; }


        // ==========================================
        // Reference Information
        // ==========================================

        [Display(Name = "شماره سند ورود کالا")]
        [StringLength(
            150,
            ErrorMessage = "شماره سند نمی‌تواند بیشتر از ۱۵۰ کاراکتر باشد.")]
#nullable enable annotations
        public string? ReferenceNumber { get; set; }
#nullable restore annotations


        // ==========================================
        // Optimistic Concurrency
        // ==========================================

        [Required(ErrorMessage = "نسخه رکورد موجودی الزامی است.")]
        [Display(Name = "نسخه رکورد موجودی")]
        public string ExpectedRowVersion { get; set; }
            = string.Empty;


        // ==========================================
        // Additional Information
        // ==========================================

        [Display(Name = "شرح ورود کالا")]
        [StringLength(
            2000,
            ErrorMessage = "شرح عملیات نمی‌تواند بیشتر از ۲۰۰۰ کاراکتر باشد.")]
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
