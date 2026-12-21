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
    public class WarehouseProductPrice : BaseEntity
    {
        // ==========================================
        // Warehouse Inventory Relation
        // ==========================================

        public int WarehouseInventoryId { get; set; }

        public WarehouseInventory WarehouseInventory
        { get; set; } = null!;


        // ==========================================
        // Pricing
        // ==========================================

        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }


        [Column(TypeName = "decimal(18,2)")]
        public decimal? DiscountedPrice { get; set; }


        // ==========================================
        // Pricing Configuration
        // ==========================================

        // استفاده از قیمت اختصاصی انبار
        public bool UseCustomPrice { get; set; } = false;


        // ==========================================
        // Last Price Update
        // ==========================================

        public DateTime? LastPriceUpdateAt { get; set; }


        public int? LastUpdatedByUserId { get; set; }


#nullable enable annotations
        public ApplicationUser? LastUpdatedByUser
#nullable restore annotations
        { get; set; }


        // ==========================================
        // Additional Information
        // ==========================================

        [MaxLength(2000)]
#nullable enable annotations
        public string? InternalNotes { get; set; }
#nullable restore annotations


        // ==========================================
        // Calculated Properties
        // ==========================================

        [NotMapped]
        public bool HasDiscount =>
            DiscountedPrice.HasValue &&
            DiscountedPrice.Value < Price;


        // قیمت مؤثر تنظیم‌شده در همین رکورد، نه لزوماً قیمت فروش کانال.
        [NotMapped]
        public decimal EffectivePrice =>
            DiscountedPrice ?? Price;


        [NotMapped]
        public decimal DiscountAmount =>
            HasDiscount
                ? Price - DiscountedPrice!.Value
                : 0;


        [NotMapped]
        public decimal DiscountPercentage =>
            Price > 0 && HasDiscount
                ? Math.Round(
                    (DiscountAmount / Price) * 100,
                    2)
                : 0;


        [NotMapped]
        public bool IsCustomPriceEnabled =>
            IsActive &&
            !IsDeleted &&
            UseCustomPrice;

        // فقط برای کانالی که استفاده از قیمت اختصاصی در آن مجاز است.
        // قیمت عمومی باید از همان ProductVariant دریافت شود.
        public decimal ResolveEffectivePrice(decimal globalEffectivePrice)
        {
            if (globalEffectivePrice < 0)
                throw new ArgumentOutOfRangeException(nameof(globalEffectivePrice));

            return IsCustomPriceEnabled
                ? EffectivePrice
                : globalEffectivePrice;
        }
    }
}
