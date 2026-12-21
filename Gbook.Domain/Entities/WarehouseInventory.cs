using Gbook.Domain.Entities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Domain.Entities
{
    public class WarehouseInventory : BaseEntity
    {
        // ==========================================
        // Warehouse Relation
        // ==========================================

        public int WarehouseId { get; set; }

        public Warehouse Warehouse { get; set; } = null!;


        // ==========================================
        // Product Variant Relation
        // ==========================================

        public int ProductVariantId { get; set; }

        public ProductVariant ProductVariant { get; set; } = null!;


        // ==========================================
        // Inventory Quantities
        // ==========================================

        // موجودی واقعی کالا در انبار
        [Range(0, int.MaxValue)]
        public int Stock { get; set; } = 0;


        // موجودی رزروشده
        [Range(0, int.MaxValue)]
        public int ReservedStock { get; set; } = 0;


        // ==========================================
        // Inventory Thresholds
        // ==========================================

        // حداقل موجودی مطلوب
        [Range(0, int.MaxValue)]
        public int MinimumStock { get; set; } = 0;


        // حداکثر موجودی مطلوب
        [Range(0, int.MaxValue)]
        public int? MaximumStock { get; set; }


        // نقطه سفارش مجدد
        [Range(0, int.MaxValue)]
        public int ReorderPoint { get; set; } = 5;


        // تعداد پیشنهادی سفارش مجدد
        [Range(0, int.MaxValue)]
        public int ReorderQuantity { get; set; } = 0;


        // آستانه هشدار کاهش موجودی
        [Range(0, int.MaxValue)]
        public int LowStockThreshold { get; set; } = 5;


        // ==========================================
        // Cost Management
        // ==========================================

        // میانگین بهای تأمین هر واحد کالا
        [Column(TypeName = "decimal(18,2)")]
        public decimal? AverageCostPrice { get; set; }


        // آخرین بهای تأمین هر واحد کالا
        [Column(TypeName = "decimal(18,2)")]
        public decimal? LastPurchasePrice { get; set; }


        // ==========================================
        // Storage Location
        // ==========================================

        // بخش انبار
        [MaxLength(100)]
#nullable enable annotations
        public string? ZoneCode { get; set; }
#nullable restore annotations


        // شماره راهرو
        [MaxLength(100)]
#nullable enable annotations
        public string? AisleCode { get; set; }
#nullable restore annotations


        // شماره قفسه
        [MaxLength(100)]
#nullable enable annotations
        public string? RackCode { get; set; }
#nullable restore annotations


        // شماره طبقه
        [MaxLength(100)]
#nullable enable annotations
        public string? ShelfCode { get; set; }
#nullable restore annotations


        // شماره محفظه
        [MaxLength(100)]
#nullable enable annotations
        public string? BinCode { get; set; }
#nullable restore annotations


        // توضیحات محل نگهداری
        [MaxLength(500)]
#nullable enable annotations
        public string? StorageLocationDescription { get; set; }
#nullable restore annotations


        // ==========================================
        // Inventory Dates
        // ==========================================

        // آخرین ورود کالا
        public DateTime? LastStockInAt { get; set; }


        // آخرین خروج کالا
        public DateTime? LastStockOutAt { get; set; }


        // آخرین انبارگردانی
        public DateTime? LastStocktakingAt { get; set; }


        // آخرین اصلاح موجودی
        public DateTime? LastAdjustmentAt { get; set; }


        // آخرین تغییر بهای تأمین
        public DateTime? LastCostUpdateAt { get; set; }


        // ==========================================
        // Inventory Configuration
        // ==========================================

        // امکان رزرو این کالا در انبار
        public bool AllowReservation { get; set; } = true;


        // امکان فروش اینترنتی این کالا از انبار
        public bool AllowOnlineSales { get; set; } = true;


        // امکان فروش حضوری این کالا از انبار
        public bool AllowInStoreSales { get; set; } = true;


        // فعال بودن هشدار موجودی
        public bool EnableStockAlerts { get; set; } = true;


        // ==========================================
        // Internal Notes
        // ==========================================

        [MaxLength(2000)]
#nullable enable annotations
        public string? InternalNotes { get; set; }
#nullable restore annotations


        // ==========================================
        // Calculated Properties
        // ==========================================

        // موجودی قابل فروش
        [NotMapped]
        public int AvailableStock =>
            Stock - ReservedStock;


        // وضعیت موجود بودن کالا
        [NotMapped]
        public bool IsInStock =>
            AvailableStock > 0;


        // اتمام موجودی قابل فروش
        [NotMapped]
        public bool IsOutOfStock =>
            AvailableStock <= 0;


        // هشدار کاهش موجودی
        [NotMapped]
        public bool IsLowStock =>
            EnableStockAlerts &&
            AvailableStock > 0 &&
            AvailableStock <= LowStockThreshold;


        // موجودی کمتر از حداقل تعیین‌شده
        [NotMapped]
        public bool IsBelowMinimumStock =>
            AvailableStock < MinimumStock;


        // موجودی بیشتر از حداکثر تعیین‌شده
        [NotMapped]
        public bool IsAboveMaximumStock =>
            MaximumStock.HasValue &&
            Stock > MaximumStock.Value;


        // نیاز به سفارش مجدد کالا
        [NotMapped]
        public bool NeedsReorder =>
            AvailableStock <= ReorderPoint;


        // ارزش تقریبی موجودی براساس میانگین بهای تأمین
        [NotMapped]
        public decimal? InventoryCostValue =>
            Stock * AverageCostPrice;

        // ==========================================
        // Inventory Transaction Relations
        // ==========================================

        public ICollection<InventoryTransaction> InventoryTransactions
        { get; set; } = new List<InventoryTransaction>();

        // ==========================================
        // Inventory Reservation Relations
        // ==========================================

        public ICollection<InventoryReservation> InventoryReservations
        { get; set; } = new List<InventoryReservation>();

        // ==========================================
        // Warehouse Price Relation
        // ==========================================

#nullable enable annotations
        public WarehouseProductPrice? WarehouseProductPrice
#nullable restore annotations
        { get; set; }


        // ==========================================
        // Price History Relations
        // ==========================================

        public ICollection<ProductPriceHistory> ProductPriceHistories
        { get; set; } = new List<ProductPriceHistory>();
    }
}
