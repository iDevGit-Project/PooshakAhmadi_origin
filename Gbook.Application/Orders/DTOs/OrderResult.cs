#nullable enable annotations
using PooshakAhmadi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Orders.DTOs
{
    public sealed record OrderResult
    {
        // ==========================================
        // Order Identification
        // ==========================================

        public int OrderId { get; init; }

        public string OrderNumber { get; init; }
            = string.Empty;

        public Guid CheckoutOperationId { get; init; }


        // ==========================================
        // Customer Information
        // ==========================================

        public int? CustomerId { get; init; }

        public int? UserId { get; init; }

        public bool IsGuestOrder =>
            !CustomerId.HasValue &&
            !UserId.HasValue;


        // ==========================================
        // Order Status
        // ==========================================

        public OrderStatus Status { get; init; }

        public OrderPaymentStatus PaymentStatus { get; init; }

        public bool IsPaid { get; init; }


        // ==========================================
        // Order Dates
        // ==========================================

        public DateTime OrderDate { get; init; }

        public DateTime? PaidAt { get; init; }


        // ==========================================
        // Sales Channel
        // ==========================================

        public SalesChannel SalesChannel { get; init; }


        // ==========================================
        // Warehouse Information
        // ==========================================

        public int? WarehouseId { get; init; }

        public Guid? ReservationGroupId { get; init; }


        // ==========================================
        // Recipient Snapshot
        // ==========================================

        public string RecipientFullName { get; init; }
            = string.Empty;

        public string RecipientMobileNumber { get; init; }
            = string.Empty;


        // ==========================================
        // Shipping Address Snapshot
        // ==========================================

        public string ShippingCountry { get; init; }
            = string.Empty;

        public string ShippingProvince { get; init; }
            = string.Empty;

        public string ShippingCity { get; init; }
            = string.Empty;

        public string ShippingAddressLine { get; init; }
            = string.Empty;

        public string? ShippingPostalCode { get; init; }


        // ==========================================
        // Financial Snapshot
        // ==========================================

        public decimal SubtotalAmount { get; init; }

        public decimal DiscountAmount { get; init; }

        public decimal ShippingAmount { get; init; }

        public string? ShippingMethodName { get; init; }

        public decimal TotalAmount { get; init; }


        // ==========================================
        // Order Items
        // ==========================================

        public IReadOnlyList<OrderItemResult> Items { get; init; }
            = Array.Empty<OrderItemResult>();


        // ==========================================
        // Additional Information
        // ==========================================

        public string? CustomerNote { get; init; }

        public string? TrackingCode { get; init; }

        public DateTime? ShippedAt { get; init; }


        // ==========================================
        // Idempotency Result
        // ==========================================

        public bool IsDuplicateOperation { get; init; }


        // ==========================================
        // Concurrency
        // ==========================================

        public byte[]? RowVersion { get; init; }
    }
}
