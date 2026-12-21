#nullable enable annotations
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.ShoppingCart.DTOs
{
    public sealed record CartSessionResult
    {
        // ==========================================
        // Shopping Cart
        // ==========================================

        public CartSummaryResult Cart { get; init; }
            = new CartSummaryResult();


        // ==========================================
        // Newly Generated Guest Token
        // ==========================================

        public string? NewGuestToken { get; init; }


        // ==========================================
        // Session Information
        // ==========================================

        public bool IsNewCart { get; init; }


        public bool IsGuestCart =>
            !Cart.CustomerId.HasValue;
    }
}
