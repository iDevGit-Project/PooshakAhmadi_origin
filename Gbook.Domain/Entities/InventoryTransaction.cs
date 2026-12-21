using Gbook.Domain.Entities;
using PooshakAhmadi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Domain.Entities
{
    public class InventoryTransaction : BaseEntity
    {
        // ==========================================
        // Warehouse Inventory Relation
        // ==========================================

        public int WarehouseInventoryId { get; set; }

        public WarehouseInventory WarehouseInventory
        { get; set; } = null!;


        // ==========================================
        // Transaction Identification
        // ==========================================

        [Required(ErrorMessage = "شماره سند گردش کالا الزامی است")]
        [MaxLength(100)]
        public string TransactionNumber { get; set; }
            = string.Empty;


        // شناسه یکتای عملیات برای جلوگیری از ثبت تکراری
        [Required]
        [MaxLength(150)]
        public string IdempotencyKey { get; set; }
            = Guid.NewGuid().ToString("N");


        // شناسه مشترک برای گروهی از تراکنش‌های مرتبط
        public Guid? OperationGroupId { get; set; }


        // ==========================================
        // Transaction Configuration
        // ==========================================

        public InventoryTransactionType TransactionType
        { get; set; }


        public DateTime TransactionDate { get; set; }
            = DateTime.UtcNow;


        // ==========================================
        // Physical Stock
        // ==========================================

        // موجودی واقعی قبل از عملیات
        public int StockBefore { get; set; }


        // مقدار تغییر موجودی واقعی
        // مقدار مثبت: افزایش
        // مقدار منفی: کاهش
        public int StockChange { get; set; }


        // موجودی واقعی پس از عملیات
        public int StockAfter { get; set; }


        // ==========================================
        // Reserved Stock
        // ==========================================

        public int ReservedStockBefore { get; set; }


        public int ReservedStockChange { get; set; }


        public int ReservedStockAfter { get; set; }


        // ==========================================
        // Cost Management
        // ==========================================

        [Column(TypeName = "decimal(18,2)")]
        public decimal? UnitCost { get; set; }


        [Column(TypeName = "decimal(18,2)")]
        public decimal? AverageCostBefore { get; set; }


        [Column(TypeName = "decimal(18,2)")]
        public decimal? AverageCostAfter { get; set; }


        // ==========================================
        // Reference Information
        // ==========================================

        public InventoryReferenceType ReferenceType
        { get; set; } = InventoryReferenceType.None;


        public int? ReferenceId { get; set; }


        [MaxLength(150)]
#nullable enable annotations
        public string? ReferenceNumber { get; set; }
#nullable restore annotations


        // ==========================================
        // Reversal Transaction
        // ==========================================

        public int? ReversedTransactionId { get; set; }


#nullable enable annotations
        public InventoryTransaction? ReversedTransaction
#nullable restore annotations
        { get; set; }


        // ==========================================
        // User Information
        // ==========================================

        public int? PerformedByUserId { get; set; }


#nullable enable annotations
        public ApplicationUser? PerformedByUser
#nullable restore annotations
        { get; set; }


        // نام کاربر در زمان انجام عملیات
        [MaxLength(250)]
#nullable enable annotations
        public string? PerformedByUserName { get; set; }
#nullable restore annotations


        // ==========================================
        // Snapshot Information
        // ==========================================

        [Required]
        [MaxLength(100)]
        public string ProductSKU { get; set; }
            = string.Empty;


        [Required]
        [MaxLength(300)]
        public string ProductTitle { get; set; }
            = string.Empty;


        [Required]
        [MaxLength(50)]
        public string WarehouseCode { get; set; }
            = string.Empty;


        [Required]
        [MaxLength(200)]
        public string WarehouseTitle { get; set; }
            = string.Empty;


        // ==========================================
        // Additional Information
        // ==========================================

        [MaxLength(2000)]
#nullable enable annotations
        public string? Description { get; set; }
#nullable restore annotations


        [MaxLength(2000)]
#nullable enable annotations
        public string? InternalNotes { get; set; }
#nullable restore annotations


        [MaxLength(45)]
#nullable enable annotations
        public string? IpAddress { get; set; }
#nullable restore annotations


        // ==========================================
        // Calculated Properties
        // ==========================================

        [NotMapped]
        public int AvailableStockBefore =>
            StockBefore - ReservedStockBefore;


        [NotMapped]
        public int AvailableStockAfter =>
            StockAfter - ReservedStockAfter;


        [NotMapped]
        public int AvailableStockChange =>
            StockChange - ReservedStockChange;


        [NotMapped]
        public decimal? TotalCost =>
            Math.Abs((long)StockChange) * UnitCost;
    }
}
