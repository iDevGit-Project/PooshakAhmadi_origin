#nullable enable annotations
using Gbook.Domain.Context;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Application.Orders.DTOs;
using PooshakAhmadi.Domain.Entities;
using PooshakAhmadi.Domain.Enums;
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
        // Change Order Status
        // ==========================================

        public async Task<OrderResult> ChangeOrderStatusAsync(
            ChangeOrderStatusRequest request,
            int actorUserId,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            // ======================================
            // Validate Order ID
            // ======================================

            if (request.OrderId <= 0)
            {
                throw new ArgumentException(
                    "شناسه سفارش معتبر نیست.");
            }


            // ======================================
            // Validate Actor User
            // ======================================

            if (actorUserId <= 0)
            {
                throw new UnauthorizedAccessException(
                    "شناسه کاربر مدیریت معتبر نیست.");
            }


            // ======================================
            // Validate RowVersion
            // ======================================

            if (request.ExpectedRowVersion == null ||
                request.ExpectedRowVersion.Length != 8)
            {
                throw new ArgumentException(
                    "نسخه معتبر سفارش الزامی است.");
            }


            // ======================================
            // Validate Reason
            // ======================================

            string? reason =
                request.Reason?.Trim();

            if (reason?.Length > 1000)
            {
                throw new ArgumentException(
                    "طول توضیحات تغییر وضعیت بیش از حد مجاز است.");
            }


            // ======================================
            // Validate Target Status
            // ======================================

            if (!Enum.IsDefined(
                typeof(OrderStatus),
                request.NewStatus))
            {
                throw new ArgumentException(
                    "وضعیت مقصد سفارش نامعتبر است.");
            }


            string? trackingCode = request.TrackingCode?.Trim();
            if (request.NewStatus == OrderStatus.Shipped &&
                (string.IsNullOrEmpty(trackingCode) || trackingCode.Length > ChangeOrderStatusRequest.TrackingCodeMaxLength))
            {
                throw new ArgumentException("ثبت ارسال به کد رهگیری معتبر نیاز دارد.");
            }


            // ======================================
            // Execute Atomic Status Change
            // ======================================

            int orderId = await ExecuteStatusWriteAsync(
                async (db, ct) =>
                {
                    // ==================================
                    // Validate Actor Existence
                    // ==================================

                    bool actorExists = await db.Users
                        .AsNoTracking()
                        .AnyAsync(
                            x => x.Id == actorUserId,
                            ct);

                    if (!actorExists)
                    {
                        throw new UnauthorizedAccessException(
                            "کاربر انجام‌دهنده عملیات یافت نشد.");
                    }


                    // ==================================
                    // Load Order
                    // ==================================

                    // Serialize writers before checking RowVersion to avoid lock conversion deadlocks.
                    var order = db.Database.IsSqlServer()
                        ? await db.Orders
                            .FromSqlInterpolated($"SELECT * FROM [Orders] WITH (UPDLOCK) WHERE [Id] = {request.OrderId}")
                            .SingleOrDefaultAsync(ct)
                        : await db.Orders.SingleOrDefaultAsync(x => x.Id == request.OrderId, ct);

                    if (order == null)
                    {
                        throw new InvalidOperationException(
                            "سفارش موردنظر یافت نشد.");
                    }


                    // ==================================
                    // Check Optimistic Concurrency
                    // ==================================

                    if (order.RowVersion == null ||
                        !order.RowVersion.SequenceEqual(
                            request.ExpectedRowVersion))
                    {
                        throw new DbUpdateConcurrencyException(
                            "اطلاعات سفارش تغییر کرده است. " +
                            "لطفاً صفحه را مجدداً بارگذاری کنید.");
                    }


                    // ==================================
                    // Prevent No-Op Transition
                    // ==================================

                    if (order.Status == request.NewStatus)
                    {
                        throw new InvalidOperationException(
                            "سفارش در حال حاضر دارای همین وضعیت است.");
                    }


                    // ==================================
                    // Validate Payment State
                    // ==================================

                    if (!order.IsPaid ||
                        order.PaymentStatus !=
                            OrderPaymentStatus.Paid ||
                        !order.PaidAt.HasValue)
                    {
                        throw new InvalidOperationException(
                            "تغییر وضعیت عملیاتی فقط برای " +
                            "سفارش پرداخت‌شده مجاز است.");
                    }


                    // ==================================
                    // Validate Allowed Transition
                    // ==================================

                    if (OrderStatusTransitions.Next(order.Status) != request.NewStatus)
                    {
                        throw new InvalidOperationException(
                            "انتقال وضعیت سفارش مجاز نیست.");
                    }


                    // ==================================
                    // Save Previous Status
                    // ==================================

                    OrderStatus previousStatus =
                        order.Status;

                    DateTime now = DateTime.UtcNow;


                    // ==================================
                    // Apply New Status
                    // ==================================

                    order.Status = request.NewStatus;


                    // ==================================
                    // Shipping Timestamp
                    // ==================================

                    if (request.NewStatus ==
                        OrderStatus.Shipped)
                    {
                        order.TrackingCode = trackingCode;
                        order.ShippedAt = now;
                    }


                    // ==================================
                    // Delivery Timestamp
                    // ==================================

                    if (request.NewStatus ==
                        OrderStatus.Delivered)
                    {
                        if (!order.ShippedAt.HasValue)
                        {
                            throw new InvalidOperationException(
                                "زمان ارسال سفارش ثبت نشده است.");
                        }

                        order.DeliveredAt = now;
                    }


                    // ==================================
                    // Create Order Status History
                    // ==================================

                    var history = new OrderStatusHistory
                    {
                        OrderId = order.Id,

                        PreviousStatus = previousStatus,

                        NewStatus = request.NewStatus,

                        ChangedAt = now,

                        ChangedByUserId = actorUserId,

                        ChangedByUserName =
                            actorUserId.ToString(),

                        Reason = reason,

                        IsSystemGenerated = false,

                        IsActive = true,

                        IsDeleted = false
                    };

                    db.OrderStatusHistories.Add(history);


                    // ==================================
                    // Persist Changes
                    // ==================================

                    await db.SaveChangesAsync(ct);

                    return order.Id;
                },
                cancellationToken);


            // ======================================
            // Read Updated Order
            // ======================================

            var updatedOrder =
                await GetOrderByIdAsync(
                    orderId,
                    cancellationToken);

            if (updatedOrder == null)
            {
                throw new InvalidOperationException(
                    "بازیابی سفارش به‌روزرسانی‌شده ناموفق بود.");
            }

            return updatedOrder;
        }

        private async Task<int> ExecuteStatusWriteAsync(
            Func<ApplicationDbContext, CancellationToken, Task<int>> operation,
            CancellationToken cancellationToken)
        {
            try
            {
                return await ExecuteWriteAsync(operation, cancellationToken);
            }
            catch (Exception ex) when (ex.GetBaseException() is SqlException { Number: 1205 })
            {
                // SQL Server rolled back this writer. Do not replay the decision automatically.
                throw new DbUpdateConcurrencyException(
                    "به دلیل تداخل هم‌زمان، تغییر وضعیت سفارش ثبت نشد.", ex);
            }
        }
    }
}
