#nullable enable annotations
using PooshakAhmadi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.ShoppingCart.DTOs
{
    public sealed record CartSummaryResult
    {
        // ==========================================
        // Cart Identification
        // ==========================================

        public int CartId { get; init; }

        public int? CustomerId { get; init; }


        // ==========================================
        // Cart Status
        // ==========================================

        public ShoppingCartStatus Status { get; init; }
            = ShoppingCartStatus.Active;


        // ==========================================
        // Sales Channel
        // ==========================================

        public SalesChannel SalesChannel { get; init; }
            = SalesChannel.Cash;


        // ==========================================
        // Cart Items
        // ==========================================

        public IReadOnlyList<CartItemResult> Items { get; init; }
            = Array.Empty<CartItemResult>();


        // ==========================================
        // Calculated Quantities
        // ==========================================

        public int UniqueItemsCount =>
            Items.Count;


        public int TotalQuantity =>
            Items.Sum(x => x.Quantity);


        public bool IsEmpty =>
            Items.Count == 0;


        // ==========================================
        // Pricing Totals
        // ==========================================

        public decimal? Subtotal { get; init; }

        public decimal? TotalDiscount { get; init; }

        public decimal? PayableAmount { get; init; }


        // ==========================================
        // Pricing Status
        // ==========================================

        public bool AreAllPricesValid =>
            Items.All(x => x.IsPriceValid);


        public bool AreAllItemsAvailable =>
            Items.All(x => x.HasSufficientStock);


        // ==========================================
        // Checkout Readiness
        // ==========================================

        public bool CanProceedToCheckout =>
            Status == ShoppingCartStatus.Active &&
            !IsEmpty &&
            AreAllPricesValid &&
            AreAllItemsAvailable &&
            PayableAmount.HasValue &&
            PayableAmount.Value > 0;


        // ==========================================
        // Activity Information
        // ==========================================

        public DateTime LastActivityAt { get; init; }

        public DateTime? PricesEvaluatedAt { get; init; }


        // ==========================================
        // Optimistic Concurrency
        // ==========================================

        public byte[]? RowVersion { get; init; }


        // ==========================================
        // Additional Information
        // ==========================================

        public string? Message { get; init; }
    }
}
