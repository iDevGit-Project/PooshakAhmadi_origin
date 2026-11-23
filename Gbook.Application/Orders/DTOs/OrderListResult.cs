using PooshakAhmadi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Orders.DTOs
{
    // ==========================================
    // Order List Item
    // ==========================================

    public sealed record OrderListItemResult
    {
        public int OrderId { get; init; }

        public string OrderNumber { get; init; }
            = string.Empty;

        public DateTime OrderDate { get; init; }

        public string RecipientFullName { get; init; }
            = string.Empty;

        public string RecipientMobileNumber { get; init; }
            = string.Empty;

        public OrderStatus Status { get; init; }

        public OrderPaymentStatus PaymentStatus { get; init; }

        public decimal TotalAmount { get; init; }

        public bool IsPaid { get; init; }
    }


    // ==========================================
    // Paginated Orders
    // ==========================================

    public sealed record OrderListResult
    {
        public IReadOnlyList<OrderListItemResult> Items
        { get; init; }
            = Array.Empty<OrderListItemResult>();

        public int PageNumber { get; init; }

        public int PageSize { get; init; }

        public int TotalRecords { get; init; }

        public int TotalPages =>
            PageSize > 0
                ? (int)Math.Ceiling(
                    (double)TotalRecords / PageSize)
                : 0;

        public bool HasPreviousPage =>
            PageNumber > 1;

        public bool HasNextPage =>
            PageNumber < TotalPages;
    }
}
