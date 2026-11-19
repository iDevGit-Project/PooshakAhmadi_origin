using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Inventory.DTOs
{
    public sealed record FulfillmentItemRequest
    {
        public int ProductVariantId { get; init; }

        public int Quantity { get; init; }
    }
}
