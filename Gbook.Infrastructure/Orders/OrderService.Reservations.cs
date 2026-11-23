using Gbook.Domain.Context;
using Gbook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PooshakAhmadi.Application.Interfaces;
using PooshakAhmadi.Application.Inventory.DTOs;
using PooshakAhmadi.Application.Orders.DTOs;
using PooshakAhmadi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Infrastructure.Orders
{
    public sealed partial class OrderService
    {
        // ==========================================
        // Resume Order And Validate Reservations
        // ==========================================

        private async Task<OrderResult> ResumeOrReadOrderAsync(
            int orderId,
            bool duplicateOperation,
            CancellationToken ct)
        {
            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var order = await db.Orders
                .AsNoTracking()
                .Include(x => x.OrderItems)
                .SingleOrDefaultAsync(
                    x => x.Id == orderId,
                    ct);

            if (order == null)
            {
                throw new KeyNotFoundException(
                    "سفارش موردنظر یافت نشد.");
            }

            // ======================================
            // Already Paid Or Completed
            // ======================================

            if (order.PaymentStatus ==
                    OrderPaymentStatus.Paid ||
                order.IsPaid)
            {
                return MapOrderResult(
                    order,
                    duplicateOperation);
            }

            // ======================================
            // Do Not Resume Terminal Orders
            // ======================================

            if (order.Status ==
                    OrderStatus.Cancelled ||
                order.Status ==
                    OrderStatus.Expired ||
                order.Status ==
                    OrderStatus.PaymentFailed)
            {
                throw new InvalidOperationException(
                    "سفارش قبلی قابل ادامه نیست. " +
                    "لطفاً Checkout جدیدی ایجاد کنید.");
            }

            if (!order.ReservationGroupId.HasValue)
            {
                throw new InvalidOperationException(
                    "شناسه گروه رزرو سفارش ثبت نشده است.");
            }

            // ======================================
            // Ensure Reservation Group
            // ======================================

            await EnsureOrderReservationsAsync(
                order,
                ct);

            // ======================================
            // Finalize Payment Readiness
            // ======================================

            await ExecuteWriteAsync(
                async (writeDb, token) =>
                {
                    var trackedOrder =
                        await writeDb.Orders
                            .SingleAsync(
                                x => x.Id == orderId,
                                token);

                    // Revalidate reservations at
                    // the point of readiness.

                    bool reservationsValid =
                        await ValidatePersistedReservationsAsync(
                            writeDb,
                            trackedOrder,
                            token);

                    if (!reservationsValid)
                    {
                        throw new InvalidOperationException(
                            "رزرو موجودی سفارش معتبر نیست.");
                    }

                    if (trackedOrder.PaymentStatus ==
                        OrderPaymentStatus.NotStarted)
                    {
                        trackedOrder.PaymentStatus =
                            OrderPaymentStatus.Pending;

                        await writeDb.SaveChangesAsync(token);
                    }

                    return true;
                },
                ct);

            // ======================================
            // Read Updated Order
            // ======================================

            await using var readScope =
                _scopeFactory.CreateAsyncScope();

            var readDb = readScope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var updatedOrder = await readDb.Orders
                .AsNoTracking()
                .Include(x => x.OrderItems)
                .SingleAsync(
                    x => x.Id == orderId,
                    ct);

            return MapOrderResult(
                updatedOrder,
                duplicateOperation);
        }


        // ==========================================
        // Ensure Order Reservations
        // ==========================================

        private async Task EnsureOrderReservationsAsync(
            Order order,
            CancellationToken ct)
        {
            if (!order.ReservationGroupId.HasValue)
            {
                throw new InvalidOperationException(
                    "گروه رزرو سفارش مشخص نیست.");
            }

            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            // ======================================
            // Read Existing Group
            // ======================================

            bool validExistingGroup =
                await ValidatePersistedReservationsAsync(
                    db,
                    order,
                    ct);

            if (validExistingGroup)
            {
                return;
            }

            // ======================================
            // Do Not Reuse Expired Reservations
            // ======================================

            var existingReservations =
                await db.InventoryReservations
                    .AsNoTracking()
                    .Where(x =>
                        x.ReservationGroupId ==
                            order.ReservationGroupId.Value)
                    .ToListAsync(ct);

            if (existingReservations.Any(x =>
                x.Status != InventoryReservationStatus.Active ||
                x.ExpiresAt <= DateTime.UtcNow))
            {
                throw new InvalidOperationException(
                    "رزرو قبلی سفارش منقضی یا خاتمه یافته است. " +
                    "برای خرید مجدد، Checkout جدید ایجاد کنید.");
            }

            // ======================================
            // Build Reservation Requests
            // ======================================

            var requests = order.OrderItems
                .Select(item =>
                {
                    if (!item.WarehouseInventoryId.HasValue ||
                        item.WarehouseInventoryId.Value <= 0)
                    {
                        throw new InvalidOperationException(
                            "شناسه موجودی انبار برای کالای سفارش نامعتبر است.");
                    }

                    return new InventoryReservationRequest
                    {
                        WarehouseInventoryId =
                            item.WarehouseInventoryId.Value,

                        Quantity = item.Quantity,

                        OperationId =
                            BuildReservationOperationId(
                                order.CheckoutOperationId,
                                item.WarehouseInventoryId.Value),

                        OrderId = order.Id,

                        OrderNumber = order.OrderNumber,

                        Description =
                            "رزرو موجودی سفارش فروشگاه پوشاک احمدی"
                    };
                })
                .ToArray();

            var groupRequest = new ReservationGroupRequest
            {
                ReservationGroupId =
                    order.ReservationGroupId.Value,

                Items = requests
            };

            // ======================================
            // Execute Central Inventory Reservation
            // ======================================

            var inventoryService =
                scope.ServiceProvider
                    .GetRequiredService<ICentralInventoryService>();

            var results =
                await inventoryService.ReserveGroupAsync(
                    groupRequest,
                    actorUserId: null,
                    cancellationToken: ct);

            // ======================================
            // Validate Reservation Response
            // ======================================

            ValidateReservationResults(
                order,
                results);

            // ======================================
            // Validate Persisted Group
            // ======================================

            bool persisted =
                await ValidatePersistedReservationsAsync(
                    db,
                    order,
                    ct);

            if (!persisted)
            {
                throw new InvalidOperationException(
                    "رزروهای سفارش در دیتابیس تأیید نشدند.");
            }
        }


        // ==========================================
        // Deterministic Reservation Operation ID
        // ==========================================

        private static Guid BuildReservationOperationId(
            Guid checkoutOperationId,
            int warehouseInventoryId)
        {
            byte[] source = Encoding.UTF8.GetBytes(
                "PA-ORDER-RESERVATION-" +
                checkoutOperationId.ToString("N") +
                "-" +
                warehouseInventoryId);

            byte[] hash = SHA256.HashData(source);

            return new Guid(hash.AsSpan(0, 16));
        }


        // ==========================================
        // Validate Reservation Results
        // ==========================================

        private static void ValidateReservationResults(
            Order order,
            IReadOnlyList<InventoryReservationResult> results)
        {
            if (results.Count != order.OrderItems.Count)
            {
                throw new InvalidOperationException(
                    "تعداد رزروهای ثبت‌شده با اقلام سفارش مطابقت ندارد.");
            }

            foreach (var item in order.OrderItems)
            {
                var matches = results
                    .Where(x =>
                        x.WarehouseInventoryId ==
                            item.WarehouseInventoryId)
                    .ToArray();

                if (matches.Length != 1)
                {
                    throw new InvalidOperationException(
                        "رزرو موجودی یکی از اقلام سفارش یافت نشد.");
                }

                var result = matches[0];

                if (!result.IsActive ||
                    result.Status !=
                        InventoryReservationStatus.Active ||
                    result.ReservationGroupId !=
                        order.ReservationGroupId ||
                    result.Quantity != item.Quantity)
                {
                    throw new InvalidOperationException(
                        "وضعیت رزرو یکی از اقلام سفارش معتبر نیست.");
                }
            }
        }


        // ==========================================
        // Validate Persisted Reservation Group
        // ==========================================

        private static async Task<bool>
            ValidatePersistedReservationsAsync(
                ApplicationDbContext db,
                Order order,
                CancellationToken ct)
        {
            if (!order.ReservationGroupId.HasValue ||
                order.OrderItems.Count == 0)
            {
                return false;
            }

            var reservations = await db.InventoryReservations
                .AsNoTracking()
                .Where(x =>
                    x.ReservationGroupId ==
                        order.ReservationGroupId.Value)
                .Select(x => new
                {
                    x.WarehouseInventoryId,
                    x.Quantity,
                    x.Status,
                    x.ExpiresAt
                })
                .ToListAsync(ct);

            if (reservations.Count !=
                order.OrderItems.Count)
            {
                return false;
            }

            foreach (var item in order.OrderItems)
            {
                var matches = reservations
                    .Where(x =>
                        x.WarehouseInventoryId ==
                            item.WarehouseInventoryId)
                    .ToArray();

                if (matches.Length != 1)
                {
                    return false;
                }

                var reservation = matches[0];

                if (reservation.Quantity != item.Quantity ||
                    reservation.Status !=
                        InventoryReservationStatus.Active ||
                    reservation.ExpiresAt <= DateTime.UtcNow)
                {
                    return false;
                }
            }

            return true;
        }


        // ==========================================
        // Map Order Result
        // ==========================================

        private static OrderResult MapOrderResult(
            Order order,
            bool duplicateOperation)
        {
            return new OrderResult
            {
                OrderId = order.Id,

                OrderNumber = order.OrderNumber,

                CheckoutOperationId =
                    order.CheckoutOperationId,

                CustomerId = order.CustomerId,

                UserId = order.UserId,

                Status = order.Status,

                PaymentStatus = order.PaymentStatus,

                IsPaid = order.IsPaid,

                OrderDate = order.OrderDate,

                PaidAt = order.PaidAt,

                SalesChannel = order.SalesChannel,

                WarehouseId = order.WarehouseId,

                ReservationGroupId =
                    order.ReservationGroupId,

                RecipientFullName =
                    order.RecipientFullName,

                RecipientMobileNumber =
                    order.RecipientMobileNumber,

                ShippingCountry =
                    order.ShippingCountry,

                ShippingProvince =
                    order.ShippingProvince,

                ShippingCity =
                    order.ShippingCity,

                ShippingAddressLine =
                    order.ShippingAddressLine,

                ShippingPostalCode =
                    order.ShippingPostalCode,

                SubtotalAmount =
                    order.SubtotalAmount,

                DiscountAmount =
                    order.DiscountAmount,

                ShippingAmount =
                    order.ShippingAmount,

                TotalAmount =
                    order.TotalAmount,

                CustomerNote =
                    order.CustomerNote,

                TrackingCode =
                    order.TrackingCode,

                IsDuplicateOperation =
                    duplicateOperation,

                RowVersion =
                    order.RowVersion?.ToArray(),

                Items = order.OrderItems
                    .OrderBy(x => x.Id)
                    .Select(x => new OrderItemResult
                    {
                        OrderItemId = x.Id,

                        ProductId = x.ProductId,

                        ProductVariantId =
                            x.ProductVariantId,

                        WarehouseInventoryId =
                            x.WarehouseInventoryId,

                        ProductTitle =
                            x.ProductTitle,

                        SKU = x.SKU,

                        ColorTitle =
                            x.ColorTitle,

                        SizeTitle =
                            x.SizeTitle,

                        Quantity = x.Quantity,

                        UnitListPrice =
                            x.UnitListPrice,

                        UnitDiscountAmount =
                            x.UnitDiscountAmount,

                        UnitFinalPrice =
                            x.Price,

                        LineSubtotal =
                            x.LineSubtotal,

                        LineDiscountAmount =
                            x.LineDiscountAmount,

                        LineTotal =
                            x.LineTotal
                    })
                    .ToArray()
            };
        }
    }
}
