#nullable enable annotations
using Gbook.Domain.Context;
using Gbook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PooshakAhmadi.Application.Orders.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Infrastructure.Orders
{
    public sealed partial class OrderService
    {
        // ==========================================
        // Get Order By ID
        // ==========================================

        public async Task<OrderResult?> GetOrderByIdAsync(
            int orderId,
            CancellationToken cancellationToken = default)
        {
            if (orderId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(orderId),
                    "شناسه سفارش نامعتبر است.");
            }

            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var order = await db.Orders
                .AsNoTracking()
                .AsSingleQuery().Include(x => x.OrderItems).ThenInclude(item => item.Components)
                .SingleOrDefaultAsync(
                    x => x.Id == orderId,
                    cancellationToken);

            if (order == null)
            {
                return null;
            }

            return MapOrderResult(
                order,
                duplicateOperation: false);
        }


        // ==========================================
        // Get Order By Number
        // ==========================================

        public async Task<OrderResult?> GetOrderByNumberAsync(
            string orderNumber,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(orderNumber))
            {
                throw new ArgumentException(
                    "شماره سفارش الزامی است.",
                    nameof(orderNumber));
            }

            orderNumber = orderNumber.Trim();

            if (orderNumber.Length > 50)
            {
                throw new ArgumentException(
                    "طول شماره سفارش نامعتبر است.",
                    nameof(orderNumber));
            }

            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var order = await db.Orders
                .AsNoTracking()
                .AsSingleQuery().Include(x => x.OrderItems).ThenInclude(item => item.Components)
                .SingleOrDefaultAsync(
                    x => x.OrderNumber == orderNumber,
                    cancellationToken);

            if (order == null)
            {
                return null;
            }

            return MapOrderResult(
                order,
                duplicateOperation: false);
        }


        // ==========================================
        // Get Customer Orders
        // ==========================================

        public async Task<OrderListResult> GetCustomerOrdersAsync(
            int authenticatedCustomerId,
            OrderListRequest request,
            CancellationToken cancellationToken = default)
        {
            if (authenticatedCustomerId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(authenticatedCustomerId),
                    "شناسه مشتری معتبر نیست.");
            }

            ArgumentNullException.ThrowIfNull(request);

            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            // ======================================
            // Customer Ownership
            // ======================================

            IQueryable<Order> query = db.Orders
                .AsNoTracking()
                .Where(x =>
                    x.CustomerId == authenticatedCustomerId);

            // ======================================
            // Apply Filters
            // ======================================

            // CustomerId from the request is ignored.
            // Ownership is determined by the trusted
            // authenticatedCustomerId parameter.

            query = ApplyOrderFilters(
                query,
                request,
                applyCustomerFilter: false);

            // ======================================
            // Build Result
            // ======================================

            return await BuildOrderListAsync(
                query,
                request,
                cancellationToken);
        }


        // ==========================================
        // Get Orders For Administration
        // ==========================================

        public async Task<OrderListResult> GetOrdersAsync(
            OrderListRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            IQueryable<Order> query = db.Orders
                .AsNoTracking();

            // ======================================
            // Apply Administrative Filters
            // ======================================

            query = ApplyOrderFilters(
                query,
                request,
                applyCustomerFilter: true);

            // ======================================
            // Build Result
            // ======================================

            return await BuildOrderListAsync(
                query,
                request,
                cancellationToken);
        }


        // ==========================================
        // Apply Order Filters
        // ==========================================

        private static IQueryable<Order> ApplyOrderFilters(
            IQueryable<Order> query,
            OrderListRequest request,
            bool applyCustomerFilter)
        {
            ArgumentNullException.ThrowIfNull(query);
            ArgumentNullException.ThrowIfNull(request);

            // ======================================
            // Search Term
            // ======================================

            if (!string.IsNullOrWhiteSpace(
                request.SearchTerm))
            {
                string search =
                    request.SearchTerm.Trim();

                if (search.Length > 200)
                {
                    throw new ArgumentException(
                        "طول عبارت جستجو بیش از حد مجاز است.");
                }

                query = query.Where(x =>
                    x.OrderNumber.Contains(search) ||
                    x.RecipientFullName.Contains(search) ||
                    x.RecipientMobileNumber.Contains(search));
            }


            // ======================================
            // Order Status Filter
            // ======================================

            if (request.Status.HasValue)
            {
                query = query.Where(x =>
                    x.Status == request.Status.Value);
            }


            // ======================================
            // Payment Status Filter
            // ======================================

            if (request.PaymentStatus.HasValue)
            {
                query = query.Where(x =>
                    x.PaymentStatus ==
                    request.PaymentStatus.Value);
            }


            // ======================================
            // Validate Date Range
            // ======================================

            if (request.FromDate.HasValue &&
                request.ToDate.HasValue &&
                request.FromDate.Value >
                    request.ToDate.Value)
            {
                throw new ArgumentException(
                    "تاریخ شروع نمی‌تواند بعد از تاریخ پایان باشد.");
            }


            // ======================================
            // From Date Filter
            // ======================================

            if (request.FromDate.HasValue)
            {
                DateTime fromDate =
                    request.FromDate.Value;

                query = query.Where(x =>
                    x.OrderDate >= fromDate);
            }


            // ======================================
            // To Date Filter
            // ======================================

            if (request.ToDate.HasValue)
            {
                DateTime toDate =
                    request.ToDate.Value;

                query = query.Where(x =>
                    x.OrderDate <= toDate);
            }


            // ======================================
            // Customer Filter - Admin Only
            // ======================================

            if (applyCustomerFilter &&
                request.CustomerId.HasValue)
            {
                int customerId =
                    request.CustomerId.Value;

                if (customerId <= 0)
                {
                    throw new ArgumentException(
                        "شناسه مشتری برای فیلتر معتبر نیست.");
                }

                query = query.Where(x =>
                    x.CustomerId == customerId);
            }

            return query;
        }


        // ==========================================
        // Build Paginated Order List
        // ==========================================

        private static async Task<OrderListResult>
            BuildOrderListAsync(
                IQueryable<Order> query,
                OrderListRequest request,
                CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(query);
            ArgumentNullException.ThrowIfNull(request);

            ct.ThrowIfCancellationRequested();

            // ======================================
            // Normalize Pagination
            // ======================================

            int pageNumber = Math.Max(
                1,
                request.PageNumber);

            int pageSize = Math.Clamp(
                request.PageSize,
                1,
                100);


            // ======================================
            // Total Records
            // ======================================

            int totalRecords =
                await query.CountAsync(ct);


            // ======================================
            // Calculate Skip
            // ======================================

            long skipLong =
                ((long)pageNumber - 1) * pageSize;

            if (skipLong > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(request),
                    "شماره صفحه از محدوده مجاز خارج است.");
            }

            int skip = (int)skipLong;


            // ======================================
            // Read Order Page
            // ======================================

            var items = await query
                .OrderByDescending(x => x.OrderDate)
                .ThenByDescending(x => x.Id)
                .Skip(skip)
                .Take(pageSize)
                .Select(x => new OrderListItemResult
                {
                    OrderId = x.Id,

                    OrderNumber = x.OrderNumber,

                    OrderDate = x.OrderDate,

                    RecipientFullName =
                        x.RecipientFullName,

                    RecipientMobileNumber =
                        x.RecipientMobileNumber,

                    Status = x.Status,

                    PaymentStatus = x.PaymentStatus,

                    TotalAmount = x.TotalAmount,

                    IsPaid = x.IsPaid
                })
                .ToListAsync(ct);


            // ======================================
            // Return Result
            // ======================================

            return new OrderListResult
            {
                Items = items,

                PageNumber = pageNumber,

                PageSize = pageSize,

                TotalRecords = totalRecords
            };
        }
    }
}
