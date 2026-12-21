#nullable enable annotations
using PooshakAhmadi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Inventory.DTOs
{
    public sealed record StockOperationResult
    {
        public Guid OperationId { get; init; }

        public int TransactionId { get; init; }

        public string TransactionNumber { get; init; }
            = string.Empty;


        public int WarehouseInventoryId { get; init; }

        public int WarehouseId { get; init; }

        public int ProductVariantId { get; init; }


        public InventoryTransactionType TransactionType
        { get; init; }


        // ==========================================
        // Stock Information
        // ==========================================

        public int StockBefore { get; init; }

        public int StockChange { get; init; }

        public int StockAfter { get; init; }


        // ==========================================
        // Reserved Stock Information
        // ==========================================

        public int ReservedStockBefore { get; init; }

        public int ReservedStockAfter { get; init; }


        // ==========================================
        // Calculated Information
        // ==========================================

        public int AvailableStockBefore =>
            StockBefore - ReservedStockBefore;


        public int AvailableStockAfter =>
            StockAfter - ReservedStockAfter;


        // ==========================================
        // Cost Information
        // ==========================================

        public decimal? AverageCostBefore { get; init; }

        public decimal? AverageCostAfter { get; init; }


        // ==========================================
        // Operation Information
        // ==========================================

        public bool IsDuplicateOperation { get; init; }

        public DateTime TransactionDate { get; init; }

        public byte[]? RowVersion { get; init; }
    }
}
