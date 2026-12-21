using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models.Warehouse
{
    /// <summary>
    /// مدل مشترک اصلاح موجودی و انبارگردانی.
    ///
    /// Quantity:
    /// موجودی نهایی صحیح یا شمارش‌شده است،
    /// نه میزان افزایش یا کاهش.
    ///
    /// عملیات صرفاً از طریق
    /// ICentralInventoryService.AdjustStockAsync
    /// انجام خواهد شد.
    /// </summary>
    public sealed class WarehouseStockAdjustmentViewModel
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

        [Display(Name = "شناسه یکتای عملیات")]
        public Guid OperationId { get; set; }


        // ==========================================
        // Adjustment Type
        // ==========================================

        /// <summary>
        /// false: اصلاح موجودی
        /// true: انبارگردانی
        ///
        /// نوع واقعی InventoryTransactionType
        /// در Controller تعیین می‌شود.
        /// </summary>
        [Display(Name = "نوع عملیات")]
        public bool IsStocktaking { get; set; }


        // ==========================================
        // Final Stock Quantity
        // ==========================================

        /// <summary>
        /// موجودی نهایی شمارش‌شده یا اصلاح‌شده.
        /// مقدار صفر نیز مجاز است.
        /// </summary>
        [Display(Name = "موجودی نهایی")]
        [Range(
            0,
            int.MaxValue,
            ErrorMessage = "موجودی نهایی باید صفر یا بیشتر باشد.")]
        public int Quantity { get; set; }


        // ==========================================
        // Reference Information
        // ==========================================

        [Display(Name = "شماره سند اصلاح موجودی")]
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
        // Adjustment Description
        // ==========================================

        [Required(
            ErrorMessage = "ثبت علت اصلاح موجودی یا انبارگردانی الزامی است.")]
        [Display(Name = "شرح و علت عملیات")]
        [StringLength(
            2000,
            ErrorMessage = "شرح عملیات نمی‌تواند بیشتر از ۲۰۰۰ کاراکتر باشد.")]
#nullable enable annotations
        public string? Description { get; set; }
#nullable restore annotations


        // ==========================================
        // Internal Notes
        // ==========================================

        [Display(Name = "یادداشت داخلی")]
        [StringLength(
            2000,
            ErrorMessage = "یادداشت داخلی نمی‌تواند بیشتر از ۲۰۰۰ کاراکتر باشد.")]
#nullable enable annotations
        public string? InternalNotes { get; set; }
#nullable restore annotations
    }
}
