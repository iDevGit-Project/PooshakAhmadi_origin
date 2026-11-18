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
    public class SalesChannelPrice : BaseEntity
    {
        // ==========================================
        // Product Variant Relation
        // ==========================================

        public int ProductVariantId { get; set; }

        public ProductVariant ProductVariant
        { get; set; } = null!;


        // ==========================================
        // Sales Channel
        // ==========================================

        public SalesChannel Channel { get; set; }
            = SalesChannel.Cash;


        // ==========================================
        // Pricing Configuration
        // ==========================================

        public bool UseCustomPrice { get; set; }
            = false;


        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }


        [Column(TypeName = "decimal(18,2)")]
        public decimal? DiscountedPrice { get; set; }


        // ==========================================
        // User Tracking
        // ==========================================

        public int? LastUpdatedByUserId { get; set; }

        public ApplicationUser? LastUpdatedByUser
        { get; set; }


        public DateTime? LastPriceUpdateAt
        { get; set; }


        // ==========================================
        // Additional Information
        // ==========================================

        [MaxLength(2000)]
        public string? InternalNotes { get; set; }


        // ==========================================
        // Calculated Properties
        // ==========================================

        [NotMapped]
        public bool IsCustomPriceEnabled =>
            IsActive &&
            !IsDeleted &&
            UseCustomPrice;


        [NotMapped]
        public decimal EffectivePrice =>
            DiscountedPrice ?? Price;


        [NotMapped]
        public bool HasDiscount =>
            DiscountedPrice.HasValue &&
            DiscountedPrice.Value < Price;


        [NotMapped]
        public decimal DiscountAmount =>
            HasDiscount
                ? Price - DiscountedPrice!.Value
                : 0;


        [NotMapped]
        public decimal DiscountPercentage =>
            HasDiscount && Price > 0

                ? Math.Round(
                    DiscountAmount / Price * 100m,
                    2)

                : 0;


        // ==========================================
        // Effective Price Resolution
        // ==========================================

        public decimal ResolveEffectivePrice(
            decimal globalEffectivePrice)
        {
            if (globalEffectivePrice < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(globalEffectivePrice));
            }

            return IsCustomPriceEnabled
                ? EffectivePrice
                : globalEffectivePrice;
        }
    }
}
