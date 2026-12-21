#nullable enable annotations
using PooshakAhmadi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Inventory.DTOs
{
    public sealed record StockOperationRequest
    {
        // ==========================================
        // Inventory Identification
        // ==========================================

        public int WarehouseInventoryId { get; init; }


        // ==========================================
        // Operation Identification
        // ==========================================

        public Guid OperationId { get; init; }


        public InventoryTransactionType TransactionType
        { get; init; }


        // ==========================================
        // Quantity & Cost
        // ==========================================

        public int Quantity { get; init; }


        public decimal? UnitCost { get; init; }


        // ==========================================
        // Reference Information
        // ==========================================

        public InventoryReferenceType ReferenceType
        { get; init; } = InventoryReferenceType.Manual;


        public int? ReferenceId { get; init; }


        public string? ReferenceNumber { get; init; }


        // ==========================================
        // Optimistic Concurrency
        // ==========================================

        public byte[] ExpectedRowVersion { get; init; }
            = Array.Empty<byte>();


        // ==========================================
        // Additional Information
        // ==========================================

        public string? Description { get; init; }


        public string? InternalNotes { get; init; }
    }
}
