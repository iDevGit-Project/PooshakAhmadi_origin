using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Inventory.DTOs
{
    public sealed record FulfillmentRequest
    {
        // ==========================================
        // Order Items
        // ==========================================

        public IReadOnlyList<FulfillmentItemRequest>
            Items
        { get; init; }
                = Array.Empty<FulfillmentItemRequest>();
    }
}
