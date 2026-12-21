#nullable enable annotations
using PooshakAhmadi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Orders.DTOs
{
    public sealed record ChangeOrderStatusRequest
    {
        public const int TrackingCodeMaxLength = 100;
        // ==========================================
        // Order Identification
        // ==========================================

        public int OrderId { get; init; }


        // ==========================================
        // Target Status
        // ==========================================

        public OrderStatus NewStatus { get; init; }


        // ==========================================
        // Change Reason
        // ==========================================

        public string? Reason { get; init; }

        public string? TrackingCode { get; init; }


        // ==========================================
        // Optimistic Concurrency
        // ==========================================

        public byte[] ExpectedRowVersion { get; init; }
            = Array.Empty<byte>();
    }
}
