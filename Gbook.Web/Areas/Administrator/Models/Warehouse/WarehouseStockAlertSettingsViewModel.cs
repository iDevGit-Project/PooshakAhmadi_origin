using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models.Warehouse
{
    /// <summary>
    /// تنظیمات هشدار موجودی و نقطه سفارش
    /// برای هر رکورد WarehouseInventory.
    ///
    /// این مدل فقط تنظیمات هشدار را تغییر می‌دهد
    /// و هیچ تغییری در Stock یا ReservedStock ندارد.
    /// </summary>
    public sealed class WarehouseStockAlertSettingsViewModel
    {
        // ==========================================
        // Inventory Identification
        // ==========================================

        [Display(Name = "شناسه موجودی انبار")]
        [Range(
            1,
            int.MaxValue,
            ErrorMessage = "شناسه موجودی انبار معتبر نیست.")]
        public int WarehouseInventoryId { get; set; }


        // ==========================================
        // Enable Stock Alerts
        // ==========================================

        [Display(Name = "فعال‌سازی هشدار موجودی")]
        public bool EnableStockAlerts { get; set; }


        // ==========================================
        // Low Stock Threshold
        // ==========================================

        [Display(Name = "آستانه هشدار موجودی کم")]
        [Range(
            0,
            int.MaxValue,
            ErrorMessage = "آستانه هشدار موجودی باید صفر یا بیشتر باشد.")]
        public int LowStockThreshold { get; set; }


        // ==========================================
        // Reorder Point
        // ==========================================

        [Display(Name = "نقطه سفارش مجدد")]
        [Range(
            0,
            int.MaxValue,
            ErrorMessage = "نقطه سفارش باید صفر یا بیشتر باشد.")]
        public int ReorderPoint { get; set; }


        // ==========================================
        // Optimistic Concurrency
        // ==========================================

        [Required(
            ErrorMessage = "نسخه رکورد موجودی الزامی است.")]
        [Display(Name = "نسخه رکورد موجودی")]
        public string ExpectedRowVersion { get; set; }
            = string.Empty;
    }
}
