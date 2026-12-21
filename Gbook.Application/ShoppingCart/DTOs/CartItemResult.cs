#nullable enable annotations
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.ShoppingCart.DTOs
{
    // ==========================================
    // Product Variant Attribute
    // ==========================================

    public sealed record CartVariantAttributeResult
    {
        public string AttributeTitle { get; init; }
            = string.Empty;

        public string ValueTitle { get; init; }
            = string.Empty;

        public string? HexColor { get; init; }
    }


    // ==========================================
    // Shopping Cart Item Result
    // ==========================================

    public sealed record CartItemResult
    {
        // ==========================================
        // Identification
        // ==========================================

        public int CartItemId { get; init; }
        public PooshakAhmadi.Domain.Enums.SaleMode SaleMode { get; init; } =
            PooshakAhmadi.Domain.Enums.SaleMode.Retail;
        public int? SalePackId { get; init; }
        public decimal? ConversionRetailPrice { get; init; }
        public IReadOnlyList<PhysicalSaleItem> PhysicalItems { get; init; } = Array.Empty<PhysicalSaleItem>();

        public SaleLineQuote? CurrentQuote => UnitFinalPrice is decimal price
            ? new(new SaleLine(CartItemId, SaleMode, SalePackId ?? ProductVariantId, Quantity),
                price, price * Quantity, PhysicalItems)
            : null;

        public int ProductId { get; init; }

        public int ProductVariantId { get; init; }


        // ==========================================
        // Product Information
        // ==========================================

        public string ProductTitle { get; init; }
            = string.Empty;

        public string ProductSlug { get; init; }
            = string.Empty;

        public string SKU { get; init; }
            = string.Empty;

        public string? ImageUrl { get; init; }


        // ==========================================
        // Dynamic Attributes
        // ==========================================

        public IReadOnlyList<CartVariantAttributeResult>
            Attributes
        { get; init; }
                = Array.Empty<CartVariantAttributeResult>();


        // ==========================================
        // Quantity
        // ==========================================

        public int Quantity { get; init; }


        // ==========================================
        // Inventory Information
        // ==========================================

        public long AvailableStock { get; init; }

        public bool IsAvailable { get; init; }

        public bool HasSufficientStock =>
            IsAvailable &&
            AvailableStock >= Quantity;


        // ==========================================
        // Unit Pricing
        // ==========================================

        public decimal? UnitListPrice { get; init; }

        public decimal? UnitFinalPrice { get; init; }


        // ==========================================
        // Discount Information
        // ==========================================

        public bool HasDiscount =>
            UnitListPrice.HasValue &&
            UnitFinalPrice.HasValue &&
            UnitFinalPrice.Value < UnitListPrice.Value;


        public decimal? UnitDiscountAmount =>
            UnitListPrice.HasValue &&
            UnitFinalPrice.HasValue

                ? Math.Max(
                    0m,
                    UnitListPrice.Value -
                    UnitFinalPrice.Value)

                : null;


        // ==========================================
        // Calculated Prices
        // ==========================================

        public decimal? LineOriginalTotal =>
            UnitListPrice.HasValue
                ? UnitListPrice.Value * Quantity
                : null;


        public decimal? LineFinalTotal =>
            UnitFinalPrice.HasValue
                ? UnitFinalPrice.Value * Quantity
                : null;


        public decimal? LineDiscountTotal =>
            LineOriginalTotal.HasValue &&
            LineFinalTotal.HasValue

                ? Math.Max(
                    0m,
                    LineOriginalTotal.Value -
                    LineFinalTotal.Value)

                : null;


        // ==========================================
        // Pricing Status
        // ==========================================

        public bool IsPriceValid { get; init; }

        public string? WarningMessage { get; init; }


        // ==========================================
        // Optimistic Concurrency
        // ==========================================

        public byte[]? RowVersion { get; init; }
    }
}
