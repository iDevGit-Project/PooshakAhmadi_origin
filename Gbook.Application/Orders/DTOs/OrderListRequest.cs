#nullable enable annotations
using PooshakAhmadi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Orders.DTOs
{
    public sealed record OrderListRequest
    {
        // ==========================================
        // Pagination
        // ==========================================

        public int PageNumber { get; init; } = 1;

        public int PageSize { get; init; } = 20;


        // ==========================================
        // Search
        // ==========================================

        public string? SearchTerm { get; init; }


        // ==========================================
        // Order Filters
        // ==========================================

        public OrderStatus? Status { get; init; }

        public OrderPaymentStatus? PaymentStatus { get; init; }


        // ==========================================
        // Date Range
        // ==========================================

        public DateTime? FromDate { get; init; }

        public DateTime? ToDate { get; init; }


        // ==========================================
        // Customer Filter
        // ==========================================

        public int? CustomerId { get; init; }
    }
}
