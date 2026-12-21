#nullable enable annotations
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Inventory.DTOs
{
    public sealed record BulkStockOperationRequest
    {
        // ==========================================
        // Bulk Operation Identification
        // ==========================================

        public Guid OperationGroupId { get; init; }


        // ==========================================
        // Inventory Operations
        // ==========================================

        public IReadOnlyList<StockOperationRequest> Items
        { get; init; }
            = Array.Empty<StockOperationRequest>();


        // ==========================================
        // Additional Information
        // ==========================================

        public string? Description { get; init; }
    }
}
