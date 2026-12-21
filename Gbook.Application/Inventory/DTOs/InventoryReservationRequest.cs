#nullable enable annotations
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Inventory.DTOs
{
    public sealed record InventoryReservationRequest
    {
        // ==========================================
        // Inventory Identification
        // ==========================================

        public int WarehouseInventoryId { get; init; }

        public int Quantity { get; init; }


        // ==========================================
        // Operation Identification
        // ==========================================

        public Guid OperationId { get; init; }


        // ==========================================
        // Order Reference
        // ==========================================

        public int? OrderId { get; init; }

        public string? OrderNumber { get; init; }


        // ==========================================
        // Additional Information
        // ==========================================

        public string? Description { get; init; }
    }
}
