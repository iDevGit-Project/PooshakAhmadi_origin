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
    public class ProductPriceHistory : BaseEntity
    {
        // ==========================================
        // Product Variant Relation
        // ==========================================

        public int ProductVariantId { get; set; }


        public ProductVariant ProductVariant
        { get; set; } = null!;


        // ==========================================
        // Warehouse Inventory Relation
        // ==========================================

        public int? WarehouseInventoryId { get; set; }


#nullable enable annotations
        public WarehouseInventory? WarehouseInventory
#nullable restore annotations
        { get; set; }


        // ==========================================
        // Price Change Identification
        // ==========================================

        [Required]
        [MaxLength(150)]
        public string IdempotencyKey { get; set; }
            = string.Empty;


        // شناسه مشترک عملیات تغییر گروهی قیمت‌ها
        public Guid? OperationGroupId { get; set; }


        // ==========================================
        // Price Classification
        // ==========================================

        public PriceScope PriceScope { get; set; }
            = PriceScope.Global;

        public SalesChannel? Channel { get; set; }

        public PriceChangeType ChangeType { get; set; }


        // ==========================================
        // Previous Prices
        // ==========================================

        [Column(TypeName = "decimal(18,2)")]
        public decimal? OldPrice { get; set; }


        [Column(TypeName = "decimal(18,2)")]
        public decimal? OldDiscountedPrice { get; set; }


        // ==========================================
        // New Prices
        // ==========================================

        [Column(TypeName = "decimal(18,2)")]
        public decimal NewPrice { get; set; }


        [Column(TypeName = "decimal(18,2)")]
        public decimal? NewDiscountedPrice { get; set; }


        // ==========================================
        // Custom Price State
        // ==========================================

        public bool? OldUseCustomPrice { get; set; }


        public bool? NewUseCustomPrice { get; set; }


        // ==========================================
        // Change Configuration
        // ==========================================

        // درصد تغییر درخواست‌شده
        [Column(TypeName = "decimal(9,2)")]
        public decimal? AppliedPercentage { get; set; }


        // مبلغ تغییر درخواست‌شده
        [Column(TypeName = "decimal(18,2)")]
        public decimal? AppliedAmount { get; set; }


        // Automatic markdown: مستقل از قیمت پایه و تخفیف دستی.
        public int? AutomaticDiscountRuleId { get; set; }
#nullable enable annotations
        public AutomaticDiscountRule? AutomaticDiscountRule { get; set; }
#nullable restore annotations

        [MaxLength(200)]
#nullable enable annotations
        public string? AutomaticDiscountRuleTitle { get; set; }
#nullable restore annotations
        public decimal? OldAutomaticPrice { get; set; }
        public decimal? NewAutomaticPrice { get; set; }
        public decimal? OldResolvedPrice { get; set; }
        public decimal? NewResolvedPrice { get; set; }
        public decimal? AutomaticCostSnapshot { get; set; }
        public decimal? AutomaticTriggerSnapshot { get; set; }
        public int? BelowCostApprovalUserId { get; set; }
        public DateTime? BelowCostApprovalAt { get; set; }
        public bool? AutomaticBelowCostAllowed { get; set; }

        // ==========================================
        // Change Date
        // ==========================================

        public DateTime ChangedAt { get; set; }
            = DateTime.UtcNow;


        // ==========================================
        // User Information
        // ==========================================

        public int? ChangedByUserId { get; set; }


#nullable enable annotations
        public ApplicationUser? ChangedByUser
#nullable restore annotations
        { get; set; }


        [MaxLength(250)]
#nullable enable annotations
        public string? ChangedByUserName { get; set; }
#nullable restore annotations


        // ==========================================
        // Product Snapshot
        // ==========================================

        [Required]
        [MaxLength(100)]
        public string ProductSKU { get; set; }
            = string.Empty;


        [Required]
        [MaxLength(300)]
        public string ProductTitle { get; set; }
            = string.Empty;


        // ==========================================
        // Warehouse Snapshot
        // ==========================================

        [MaxLength(50)]
#nullable enable annotations
        public string? WarehouseCode { get; set; }
#nullable restore annotations


        [MaxLength(200)]
#nullable enable annotations
        public string? WarehouseTitle { get; set; }
#nullable restore annotations


        // ==========================================
        // Additional Information
        // ==========================================

        [MaxLength(2000)]
#nullable enable annotations
        public string? Reason { get; set; }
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
        public decimal? PriceDifference =>
            OldPrice.HasValue
                ? NewPrice - OldPrice.Value
                : null;


        // این دو مقدار، قیمت مؤثر ثبت‌شده در محدوده همین سند هستند.
        // در صورت غیرفعال بودن قیمت اختصاصی، قیمت عمومی تاریخی را بازسازی نمی‌کنند.
        [NotMapped]
        public decimal? OldEffectivePrice =>
            OldDiscountedPrice ?? OldPrice;


        [NotMapped]
        public decimal NewEffectivePrice =>
            NewDiscountedPrice ?? NewPrice;


        [NotMapped]
        public decimal? PriceChangePercentage =>
            OldPrice.HasValue && OldPrice.Value > 0
                ? Math.Round(
                    ((NewPrice - OldPrice.Value)
                        / OldPrice.Value) * 100,
                    2)
                : null;
    }
}
