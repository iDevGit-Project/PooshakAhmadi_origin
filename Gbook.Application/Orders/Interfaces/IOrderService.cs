#nullable enable annotations
using PooshakAhmadi.Application.Orders.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Orders.Interfaces
{
    public interface IOrderService
    {
        Task<int> CreateOrderReturnAsync(CreateOrderReturnRequest request, int actorUserId, CancellationToken ct = default);
        Task<int> ChangeOrderReturnAsync(ChangeOrderReturnRequest request, int actorUserId, CancellationToken ct = default);

        Task<IReadOnlyList<ShippingQuote>> GetShippingQuotesAsync(
            ShippingDestination destination, CancellationToken cancellationToken = default);

        // ==========================================
        // Create Order
        // ==========================================

        Task<OrderResult> CreateOrderAsync(
            CreateOrderRequest request,
            CancellationToken cancellationToken = default);


        // ==========================================
        // Get Order By ID
        // ==========================================

        Task<OrderResult?> GetOrderByIdAsync(
            int orderId,
            CancellationToken cancellationToken = default);


        // ==========================================
        // Get Order By Order Number
        // ==========================================

        Task<OrderResult?> GetOrderByNumberAsync(
            string orderNumber,
            CancellationToken cancellationToken = default);


        // ==========================================
        // Get Customer Orders
        // ==========================================

        Task<OrderListResult> GetCustomerOrdersAsync(
            int authenticatedCustomerId,
            OrderListRequest request,
            CancellationToken cancellationToken = default);


        // ==========================================
        // Get Orders For Administration
        // ==========================================

        Task<OrderListResult> GetOrdersAsync(
            OrderListRequest request,
            CancellationToken cancellationToken = default);


        // ==========================================
        // Change Order Status
        // ==========================================

        Task<OrderResult> ChangeOrderStatusAsync(
            ChangeOrderStatusRequest request,
            int actorUserId,
            CancellationToken cancellationToken = default);
    }
}
