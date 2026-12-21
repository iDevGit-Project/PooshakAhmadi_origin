#nullable enable annotations
using PooshakAhmadi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Inventory.DTOs
{
    public sealed record PriceChangeResult
    {
        // ==========================================
        // Operation Information
        // ==========================================

        public Guid OperationId { get; init; }

        public Guid? OperationGroupId { get; init; }

        public int PriceHistoryId { get; init; }


        // ==========================================
        // Product Information
        // ==========================================

        public int ProductVariantId { get; init; }

        public int? WarehouseInventoryId { get; init; }

        public string SKU { get; init; } = string.Empty;

        public string ProductTitle { get; init; }
            = string.Empty;


        // ==========================================
        // Pricing Classification
        // ==========================================

        public PriceScope PriceScope { get; init; }

        public PriceChangeType ChangeType { get; init; }


        // ==========================================
        // Previous Price
        // ==========================================

        public decimal? OldPrice { get; init; }

        public decimal? OldDiscountedPrice { get; init; }

        public bool? OldUseCustomPrice { get; init; }


        // ==========================================
        // New Price
        // ==========================================

        public decimal NewPrice { get; init; }

        public decimal? NewDiscountedPrice { get; init; }

        public bool? NewUseCustomPrice { get; init; }


        // ==========================================
        // Calculated Properties
        // ==========================================

        public decimal? OldEffectivePrice =>
            OldDiscountedPrice ?? OldPrice;

        public decimal NewEffectivePrice =>
            NewDiscountedPrice ?? NewPrice;

        public decimal? PriceDifference =>
            OldPrice.HasValue
                ? NewPrice - OldPrice.Value
                : null;

        public decimal? PriceChangePercentage =>
            OldPrice.HasValue && OldPrice.Value > 0

                ? Math.Round(
                    (NewPrice - OldPrice.Value) /
                    OldPrice.Value * 100m,
                    2)

                : null;


        // ==========================================
        // Operation Status
        // ==========================================

        public DateTime ChangedAt { get; init; }

        public bool IsDuplicateOperation { get; init; }

        public byte[]? RowVersion { get; init; }
    }
}
