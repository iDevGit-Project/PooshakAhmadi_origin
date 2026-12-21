#nullable enable annotations
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.ShoppingCart.DTOs
{
    public sealed record CartAccessContext
    {
        // ==========================================
        // Authenticated Customer
        // ==========================================

        public int? CustomerId { get; init; }


        // ==========================================
        // Guest Cart Token
        // ==========================================

        public string? GuestToken { get; init; }


        // ==========================================
        // Calculated Properties
        // ==========================================

        public bool IsAuthenticatedCustomer =>
            CustomerId.HasValue && CustomerId.Value > 0;


        public bool IsGuest =>
            !CustomerId.HasValue;


        // ==========================================
        // Factory Methods
        // ==========================================

        public static CartAccessContext ForCustomer(
            int customerId)
        {
            if (customerId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(customerId));
            }

            return new CartAccessContext
            {
                CustomerId = customerId
            };
        }


        public static CartAccessContext ForGuest(
            string? guestToken = null)
        {
            return new CartAccessContext
            {
                CustomerId = null,
                GuestToken = guestToken
            };
        }
    }
}
