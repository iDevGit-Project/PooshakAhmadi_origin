#nullable enable annotations
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Inventory.DTOs
{
    public sealed record InitializeInventoryRequest
    {
        // ==========================================
        // Warehouse & Product Identification
        // ==========================================

        public int WarehouseId { get; init; }

        public int ProductVariantId { get; init; }


        // ==========================================
        // Inventory Configuration
        // ==========================================

        public int MinimumStock { get; init; } = 0;

        public int? MaximumStock { get; init; }

        public int LowStockThreshold { get; init; } = 5;

        public int ReorderPoint { get; init; } = 5;

        public int ReorderQuantity { get; init; } = 0;


        // ==========================================
        // Sales Permissions
        // ==========================================

        public bool AllowOnlineSales { get; init; } = true;

        public bool AllowInStoreSales { get; init; } = true;

        public bool AllowReservation { get; init; } = true;

        public bool EnableStockAlerts { get; init; } = true;


        // ==========================================
        // Additional Information
        // ==========================================

        public string? InternalNotes { get; init; }
    }
}
