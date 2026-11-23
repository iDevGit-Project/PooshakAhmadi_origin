using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.ShoppingCart.DTOs
{
    public sealed record RemoveCartItemRequest
    {
        // ==========================================
        // Cart Item Identification
        // ==========================================

        public int CartItemId { get; init; }


        // ==========================================
        // Optimistic Concurrency
        // ==========================================

        public byte[] ExpectedRowVersion { get; init; }
            = Array.Empty<byte>();
    }
}
