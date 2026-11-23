using PooshakAhmadi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.ShoppingCart.DTOs
{
    public sealed record ChangeCartSalesChannelRequest
    {
        // ==========================================
        // Selected Sales Channel
        // ==========================================

        public SalesChannel SalesChannel { get; init; }
            = SalesChannel.Cash;


        // ==========================================
        // Optimistic Concurrency
        // ==========================================

        public byte[] ExpectedCartRowVersion { get; init; }
            = Array.Empty<byte>();
    }
}
