#nullable enable annotations
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Inventory.DTOs
{
    // ==========================================
    // Fulfillment Item Result
    // ==========================================

    public sealed record FulfillmentItemResult
    {
        public int WarehouseInventoryId { get; init; }

        public int ProductVariantId { get; init; }

        public int RequestedQuantity { get; init; }

        public int AvailableQuantity { get; init; }

        public string SKU { get; init; } = string.Empty;
    }


    // ==========================================
    // Fulfillment Warehouse Result
    // ==========================================

    public sealed record FulfillmentResult
    {
        public bool IsSuccessful { get; init; }

        public int? WarehouseId { get; init; }

        public string? WarehouseCode { get; init; }

        public string? WarehouseTitle { get; init; }

        public bool IsDefaultWarehouse { get; init; }

        public int? FulfillmentPriority { get; init; }

        public IReadOnlyList<FulfillmentItemResult>
            Items
        { get; init; }
                = Array.Empty<FulfillmentItemResult>();

        public string? Message { get; init; }
    }
}
