using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Inventory.DTOs
{
    public sealed record SetDefaultWarehouseRequest
    {
        // ==========================================
        // Warehouse Identification
        // ==========================================

        public int WarehouseId { get; init; }


        // ==========================================
        // Optimistic Concurrency
        // ==========================================

        public byte[] ExpectedRowVersion { get; init; }
            = Array.Empty<byte>();
    }
}
