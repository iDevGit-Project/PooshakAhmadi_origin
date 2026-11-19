using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Inventory.DTOs
{
    public sealed record BulkPriceChangeRequest
    {
        // ==========================================
        // Operation Group
        // ==========================================

        public Guid OperationGroupId { get; init; }


        // ==========================================
        // Price Operations
        // ==========================================

        public IReadOnlyList<PriceChangeRequest> Items
        { get; init; }
            = Array.Empty<PriceChangeRequest>();
    }
}
