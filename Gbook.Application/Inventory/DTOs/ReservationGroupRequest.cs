using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Inventory.DTOs
{
    public sealed record ReservationGroupRequest
    {
        // ==========================================
        // Group Identification
        // ==========================================

        public Guid ReservationGroupId { get; init; }


        // ==========================================
        // Order Items
        // ==========================================

        public IReadOnlyList<InventoryReservationRequest>
            Items
        { get; init; }
                = Array.Empty<InventoryReservationRequest>();
    }
}
