#nullable enable annotations
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Orders.DTOs
{
    public sealed record OrderItemComponentResult(int ProductVariantId, string SKU, int Quantity);

    public sealed record OrderItemResult
    {
        // ==========================================
        // Identification
        // ==========================================

        public int OrderItemId { get; init; }

        public int ProductId { get; init; }
        public PooshakAhmadi.Domain.Enums.SaleMode SaleMode { get; init; } =
            PooshakAhmadi.Domain.Enums.SaleMode.Retail;
        public IReadOnlyList<OrderItemComponentResult> Components { get; init; } = Array.Empty<OrderItemComponentResult>();

        public int? ProductVariantId { get; init; }

        public int? WarehouseInventoryId { get; init; }


        // ==========================================
        // Product Snapshot
        // ==========================================

        public string ProductTitle { get; init; }
            = string.Empty;

        public string SKU { get; init; }
            = string.Empty;

        public string? ColorTitle { get; init; }

        public string? SizeTitle { get; init; }


        // ==========================================
        // Quantity
        // ==========================================

        public int Quantity { get; init; }


        // ==========================================
        // Financial Snapshot
        // ==========================================

        public decimal UnitListPrice { get; init; }

        public decimal UnitDiscountAmount { get; init; }

        public decimal UnitFinalPrice { get; init; }


        // ==========================================
        // Line Totals
        // ==========================================

        public decimal LineSubtotal { get; init; }

        public decimal LineDiscountAmount { get; init; }

        public decimal LineTotal { get; init; }
    }
}
