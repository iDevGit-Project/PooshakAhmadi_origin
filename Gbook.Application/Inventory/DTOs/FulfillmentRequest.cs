using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Inventory.DTOs
{
    public sealed record FulfillmentRequest
    {
        public static FulfillmentRequest ForCart(
            IEnumerable<PooshakAhmadi.Application.ShoppingCart.DTOs.CartItemResult> lines) =>
            new()
            {
                Items = lines.SelectMany(line => line.PhysicalItems)
                    .GroupBy(item => item.SkuId)
                    .Select(group => new FulfillmentItemRequest
                    {
                        ProductVariantId = group.Key,
                        Quantity = group.Sum(item => item.Units)
                    }).ToArray()
            };

        // ==========================================
        // Order Items
        // ==========================================

        public IReadOnlyList<FulfillmentItemRequest>
            Items
        { get; init; }
                = Array.Empty<FulfillmentItemRequest>();
    }
}
