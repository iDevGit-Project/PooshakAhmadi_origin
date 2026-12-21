#nullable enable annotations
using PooshakAhmadi.Application.ShoppingCart.DTOs;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Orders.DTOs
{
    public sealed record CreateOrderRequest
    {
        // ==========================================
        // Checkout Operation Identification
        // ==========================================

        public Guid CheckoutOperationId { get; init; }


        // ==========================================
        // Customer / Guest Cart
        // ==========================================

        [Required]

        public CartAccessContext CartAccess { get; init; }
            = new CartAccessContext();


        // ==========================================
        // Recipient Information
        // ==========================================

        [Required]

        public OrderRecipientRequest Recipient { get; init; }
            = new OrderRecipientRequest();


        // ==========================================
        // Shipping Address
        // ==========================================

        [Required]

        public OrderShippingAddressRequest ShippingAddress
        { get; init; }
            = new OrderShippingAddressRequest();


        // ==========================================
        // Customer Description
        // ==========================================

        [MaxLength(2000)]

        public string? CustomerNote { get; init; }


        // ==========================================
        // Cart Concurrency
        // ==========================================

        public byte[]? ExpectedCartRowVersion { get; init; }
        public ShippingConfirmation? ConfirmedShipping { get; init; }

        public IReadOnlyList<PooshakAhmadi.Application.ShoppingCart.SaleLineQuote> ConfirmedLines { get; init; } =
            Array.Empty<PooshakAhmadi.Application.ShoppingCart.SaleLineQuote>();
    }
}
