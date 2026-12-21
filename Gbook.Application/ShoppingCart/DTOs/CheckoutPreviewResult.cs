#nullable enable annotations
using PooshakAhmadi.Application.Inventory.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.ShoppingCart.DTOs
{
    public sealed record CheckoutPreviewResult
    {
        // ==========================================
        // Cart Snapshot
        // ==========================================

        public CartSummaryResult? Cart { get; init; }

        // ==========================================
        // Warehouse Selection
        // ==========================================

        public FulfillmentResult? Fulfillment { get; init; }

        // ==========================================
        // Checkout Validation
        // ==========================================

        public bool CanProceed { get; init; }

        // ==========================================
        // Financial Preview
        // ==========================================

        public decimal? Subtotal { get; init; }

        public decimal? TotalDiscount { get; init; }

        public decimal? ItemsPayableAmount { get; init; }

        // Shipping cost is calculated later.
        public bool ShippingCostCalculated { get; init; } = false;

        // ==========================================
        // Warnings
        // ==========================================

        public IReadOnlyList<string> Warnings { get; init; }
            = Array.Empty<string>();

        // ==========================================
        // Evaluation Timestamp
        // ==========================================

        public DateTime EvaluatedAt { get; init; }
            = DateTime.UtcNow;
    }
}
