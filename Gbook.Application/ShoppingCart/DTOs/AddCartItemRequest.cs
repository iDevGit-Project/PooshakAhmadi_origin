using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.ShoppingCart.DTOs
{
    public sealed record AddCartItemRequest
    {
        // ==========================================
        // Product Variant
        // ==========================================

        public int ProductVariantId { get; init; }
        public int? SalePackId { get; init; }
        public PooshakAhmadi.Domain.Enums.SaleMode SaleMode { get; init; } =
            PooshakAhmadi.Domain.Enums.SaleMode.Retail;


        // ==========================================
        // Requested Quantity
        // ==========================================

        public int Quantity { get; init; } = 1;
    }
}
