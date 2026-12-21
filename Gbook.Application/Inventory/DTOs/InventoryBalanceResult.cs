#nullable enable annotations
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Inventory.DTOs
{
    public sealed record InventoryBalanceResult
    {
        public int WarehouseInventoryId { get; init; }

        public int WarehouseId { get; init; }

        public int ProductVariantId { get; init; }


        public string WarehouseCode { get; init; }
            = string.Empty;

        public string WarehouseTitle { get; init; }
            = string.Empty;


        public string ProductTitle { get; init; }
            = string.Empty;

        public string SKU { get; init; }
            = string.Empty;


        // ==========================================
        // Inventory Balance
        // ==========================================

        public int Stock { get; init; }

        public int ReservedStock { get; init; }

        public int AvailableStock =>
            Stock - ReservedStock;


        public int LowStockThreshold { get; init; }


        // ==========================================
        // Financial Information
        // ==========================================

        public decimal? AverageCostPrice { get; init; }

        public decimal? LastPurchasePrice { get; init; }

        public decimal? InventoryCostValue =>
            Stock * AverageCostPrice;


        // ==========================================
        // Inventory Status
        // ==========================================

        public bool IsActive { get; init; }

        public bool IsDeleted { get; init; }

        public bool EnableStockAlerts { get; init; }

        public bool IsOutOfStock =>
            AvailableStock <= 0;

        public bool IsLowStock =>
            EnableStockAlerts &&
            AvailableStock > 0 &&
            AvailableStock <= LowStockThreshold;


        public byte[]? RowVersion { get; init; }
    }
}
