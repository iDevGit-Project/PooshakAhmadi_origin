#nullable enable annotations
using PooshakAhmadi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Inventory.DTOs
{
    public sealed record PriceChangeRequest
    {
        // ==========================================
        // Operation Identification
        // ==========================================

        public Guid OperationId { get; init; }


        // ==========================================
        // Product Identification
        // ==========================================

        public int ProductVariantId { get; init; }

        public int? WarehouseInventoryId { get; init; }


        // ==========================================
        // Price Configuration
        // ==========================================

        public PriceScope PriceScope { get; init; }
            = PriceScope.Global;

        public PriceChangeType ChangeType { get; init; }


        // ==========================================
        // Direct Pricing
        // ==========================================

        public decimal? Price { get; init; }

        public decimal? DiscountedPrice { get; init; }


        // ==========================================
        // Percentage / Amount / Discount Value
        // ==========================================

        public decimal? Value { get; init; }


        // ==========================================
        // Optimistic Concurrency
        // ==========================================

        public byte[]? ExpectedRowVersion { get; init; }


        // ==========================================
        // Additional Information
        // ==========================================

        public string? Reason { get; init; }
    }
}
