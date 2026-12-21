#nullable enable annotations
using Gbook.Domain.Context;
using Gbook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PooshakAhmadi.Application.Interfaces;
using PooshakAhmadi.Application.Inventory.DTOs;
using PooshakAhmadi.Application.Orders.DTOs;
using PooshakAhmadi.Domain.Entities;
using PooshakAhmadi.Infrastructure.Inventory;
using PooshakAhmadi.Infrastructure.ShoppingCart;
using PooshakAhmadi.Application.ShoppingCart;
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
        // Create Order
        // ==========================================

        public async Task<OrderResult> CreateOrderAsync(
            CreateOrderRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            // ======================================
            // Validate Checkout Operation
            // ======================================

            if (request.CheckoutOperationId == Guid.Empty)
            {
                throw new ArgumentException(
                    "شناسه عملیات Checkout معتبر نیست.");
            }

            if (request.CartAccess == null)
            {
                throw new ArgumentException(
                    "اطلاعات دسترسی سبد خرید الزامی است.");
            }

            ValidateRecipient(request.Recipient);

            ValidateShippingAddress(request.ShippingAddress);

            // ======================================
            // Check Existing Order
            // ======================================

            var existing = await FindExistingOrderForRequestAsync(
                request,
                cancellationToken);

            if (existing != null)
            {
                return await ResumeOrReadOrderAsync(
                    existing.Id,
                    true,
                    cancellationToken);
            }

            var confirmedShipping = request.ConfirmedShipping
                ?? throw new InvalidOperationException("روش و هزینهٔ ارسال را تأیید کنید.");

            // ======================================
            // Build Checkout Snapshot
            // ======================================

            var snapshot = await BuildCheckoutSnapshotAsync(
                request,
                cancellationToken);

            // ======================================
            // Build Order Items
            // ======================================

            var orderItems = BuildOrderItems(snapshot);

            ValidateFinancialSnapshot(
                snapshot,
                orderItems);

            // ======================================
            // Select Fulfillment Warehouse
            // ======================================

            await using var fulfillmentScope =
                _scopeFactory.CreateAsyncScope();

            var inventoryService =
                fulfillmentScope.ServiceProvider
                    .GetRequiredService<ICentralInventoryService>();

            var fulfillmentRequest = FulfillmentRequest.ForCart(snapshot.Items);

            var fulfillment = await inventoryService
                .SelectFulfillmentWarehouseAsync(
                    fulfillmentRequest,
                    cancellationToken);

            if (!fulfillment.IsSuccessful ||
                !fulfillment.WarehouseId.HasValue ||
                fulfillment.WarehouseId.Value <= 0)
            {
                throw new InvalidOperationException(
                    fulfillment.Message ??
                    "انبار مناسبی برای تأمین سفارش یافت نشد.");
            }

            // ======================================
            // Validate Fulfillment Items
            // ======================================

            ValidateFulfillmentItems(fulfillmentRequest, fulfillment);

            // ======================================
            // Build Reservation Group ID
            // ======================================

            Guid reservationGroupId =
                BuildReservationGroupId(
                    request.CheckoutOperationId);

            // ======================================
            // Persist Order
            // ======================================

            int orderId;

            try
            {
                orderId = await ExecuteWriteAsync(
                    async (db, ct) =>
                    {
                        // --------------------------
                        // Check Duplicate Operation
                        // --------------------------

                        var previous = await db.Orders
                            .SingleOrDefaultAsync(
                                x =>
                                    x.CheckoutOperationId ==
                                    request.CheckoutOperationId,
                                ct);

                        if (previous != null)
                        {
                            return previous.Id;
                        }

                        // --------------------------
                        // Validate Cart Concurrency
                        // --------------------------

                        await ValidateCartSnapshotInDbAsync(
                            db,
                            snapshot,
                            ct);

                        // --------------------------
                        // Resolve Shipping Address
                        // --------------------------

                        var shippingAddress =
                            await ResolveShippingAddressAsync(
                                db,
                                snapshot.CustomerId,
                                request.ShippingAddress,
                                ct);

                        var shipping = (await ReadShippingQuotesAsync(db, confirmedShipping.Destination, ct))
                            .SingleOrDefault(quote => quote.MethodId == confirmedShipping.Quote.MethodId);
                        if (shipping == null || shipping != confirmedShipping.Quote ||
                            !shipping.FitsOrder(snapshot.PayableAmount) || shippingAddress.Country.Trim() != "ایران")
                        {
                            throw new DbUpdateConcurrencyException("روش یا هزینهٔ ارسال تغییر کرده است. مبلغ جدید را تأیید کنید.");
                        }

                        // --------------------------
                        // Build Order
                        // --------------------------

                        var order = new Order
                        {
                            OrderNumber = GenerateOrderNumber(),

                            CheckoutOperationId =
                                request.CheckoutOperationId,

                            OrderDate = DateTime.UtcNow,

                            CustomerId = snapshot.CustomerId,

                            CustomerShoppingCartId =
                                snapshot.CartId,

                            WarehouseId =
                                fulfillment.WarehouseId.Value,

                            ReservationGroupId =
                                reservationGroupId,

                            Status =
                                OrderStatus.PendingPayment,

                            PaymentStatus =
                                OrderPaymentStatus.NotStarted,

                            IsPaid = false,

                            SalesChannel =
                                snapshot.SalesChannel,

                            // ----------------------
                            // Financial Snapshot
                            // ----------------------

                            SubtotalAmount =
                                snapshot.Subtotal,

                            DiscountAmount =
                                snapshot.Discount,

                            ShippingAmount = shipping.Amount,

                            ShippingMethodName = shipping.MethodName,

                            TotalAmount =
                                snapshot.PayableAmount + shipping.Amount,

                            // ----------------------
                            // Recipient Snapshot
                            // ----------------------

                            RecipientFullName =
                                request.Recipient.FullName.Trim(),

                            RecipientMobileNumber =
                                request.Recipient.MobileNumber.Trim(),

                            // ----------------------
                            // Address Snapshot
                            // ----------------------

                            ShippingCountry =
                                shippingAddress.Country.Trim(),

                            ShippingProvince =
                                shippingAddress.Province.Trim(),

                            ShippingCity =
                                shippingAddress.City.Trim(),

                            ShippingAddressLine =
                                shippingAddress.AddressLine.Trim(),

                            ShippingPostalCode =
                                shippingAddress.PostalCode?.Trim(),

                            CustomerNote =
                                request.CustomerNote?.Trim(),

                            IsActive = true,

                            IsDeleted = false
                        };

                        // --------------------------
                        // Assign Order Items
                        // --------------------------

                        var inventoryBySku = fulfillment.Items.ToDictionary(x => x.ProductVariantId, x => x.WarehouseInventoryId);
                        var packSkuIds = snapshot.Items.Where(x => x.SaleMode == SaleMode.Pack)
                            .SelectMany(x => x.PhysicalItems).Select(x => x.SkuId).Distinct().ToArray();
                        var packSkus = await db.ProductVariants.AsNoTracking().Where(v => packSkuIds.Contains(v.Id))
                            .ToDictionaryAsync(v => v.Id, v => v.SKU, ct);
                        foreach (var (item, line) in orderItems.Zip(snapshot.Items))
                        {
                            if (item.SaleMode == SaleMode.Pack)
                            {
                                foreach (var component in line.PhysicalItems)
                                    item.Components.Add(new OrderItemComponent
                                    {
                                        ProductVariantId = component.SkuId,
                                        SKU = packSkus[component.SkuId],
                                        WarehouseInventoryId = inventoryBySku[component.SkuId],
                                        Quantity = component.Units
                                    });
                            }
                            else
                            {
                                item.WarehouseInventoryId = inventoryBySku[line.ProductVariantId];
                            }
                            order.OrderItems.Add(item);
                        }

                        // --------------------------
                        // Initial Status History
                        // --------------------------

                        order.StatusHistories.Add(
                            new OrderStatusHistory
                            {
                                PreviousStatus = null,

                                NewStatus =
                                    OrderStatus.PendingPayment,

                                ChangedAt = DateTime.UtcNow,

                                IsSystemGenerated = true,

                                Reason =
                                    "ایجاد سفارش از سبد خرید.",

                                IsActive = true,

                                IsDeleted = false
                            });

                        // --------------------------
                        // Save Order
                        // --------------------------

                        db.Orders.Add(order);

                        await db.SaveChangesAsync(ct);
                        var reservations = await fulfillmentScope.ServiceProvider
                            .GetRequiredService<CentralInventoryService>()
                            .ReserveGroupInTransactionAsync(db, BuildReservationRequest(order), ct);
                        ValidateReservationResults(order, reservations);
                        order.PaymentStatus = OrderPaymentStatus.Pending;
                        var converted = await db.CustomerShoppingCarts
                            .Where(c => c.Id == snapshot.CartId && c.Status == ShoppingCartStatus.Active)
                            .ExecuteUpdateAsync(set => set
                                .SetProperty(c => c.Status, ShoppingCartStatus.ConvertedToOrder)
                                .SetProperty(c => c.ConvertedAt, DateTime.UtcNow)
                                .SetProperty(c => c.LastActivityAt, DateTime.UtcNow), ct);
                        if (converted != 1)
                            throw new DbUpdateConcurrencyException("سبد قبلاً به سفارش تبدیل شده است.");
                        await db.SaveChangesAsync(ct);

                        return order.Id;
                    },
                    cancellationToken);
            }
            catch (DbUpdateException)
            {
                // A concurrent request may have
                // created this checkout operation.

                var concurrentOrder =
                    await FindExistingOrderForRequestAsync(
                        request,
                        cancellationToken);

                if (concurrentOrder == null)
                {
                    throw;
                }

                orderId = concurrentOrder.Id;
            }

            // ======================================
            // Reserve Inventory
            // ======================================

            return await ResumeOrReadOrderAsync(
                orderId,
                false,
                cancellationToken);
        }


        // ==========================================
        // Find Existing Order With Ownership
        // ==========================================

        private async Task<Order?>
            FindExistingOrderForRequestAsync(
                CreateOrderRequest request,
                CancellationToken ct)
        {
            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            return await FindExistingCheckoutOrderAsync(
                db,
                request.CheckoutOperationId,
                request.CartAccess,
                ct);
        }


        // ==========================================
        // Validate Cart Snapshot In Database
        // ==========================================

        private async Task ValidateCartSnapshotInDbAsync(
            ApplicationDbContext db,
            CheckoutSnapshot snapshot,
            CancellationToken ct)
        {
            var cart = await db.CustomerShoppingCarts
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id == snapshot.CartId &&
                        x.Status ==
                            ShoppingCartStatus.Active &&
                        x.IsActive &&
                        !x.IsDeleted,
                    ct);

            if (cart == null)
            {
                throw new InvalidOperationException(
                    "سبد خرید دیگر فعال نیست.");
            }

            if (cart.CustomerId != snapshot.CustomerId ||
                cart.SalesChannel != snapshot.SalesChannel)
            {
                throw new DbUpdateConcurrencyException(
                    "اطلاعات سبد خرید تغییر کرده است.");
            }

            if (cart.RowVersion == null ||
                !cart.RowVersion.SequenceEqual(
                    snapshot.CartRowVersion))
            {
                throw new DbUpdateConcurrencyException(
                    "سبد خرید تغییر کرده است؛ " +
                    "لطفاً آن را دوباره بارگذاری کنید.");
            }

            // ======================================
            // Validate Cart Item Quantities
            // ======================================

            var currentItems =
                await db.CustomerShoppingCartItems
                    .AsNoTracking()
                    .Where(x =>
                        x.CustomerShoppingCartId ==
                            snapshot.CartId &&
                        x.IsActive &&
                        !x.IsDeleted)
                    .Select(x => new
                    {
                        x.Id,
                        x.SaleMode,
                        x.SalePackId,
                        x.ProductVariantId,
                        x.RowVersion,
                        x.Quantity
                    })
                    .ToListAsync(ct);

            if (currentItems.Count != snapshot.Items.Count)
            {
                throw new DbUpdateConcurrencyException(
                    "اقلام سبد خرید تغییر کرده‌اند.");
            }

            foreach (var item in snapshot.Items)
            {
                bool exists = currentItems.Any(x =>
                    x.Id == item.CartItemId && x.SaleMode == item.SaleMode &&
                    x.SalePackId == item.SalePackId && (x.ProductVariantId ?? 0) == item.ProductVariantId &&
                    x.Quantity == item.Quantity && x.RowVersion != null && item.RowVersion != null &&
                    x.RowVersion.SequenceEqual(item.RowVersion));

                if (!exists)
                {
                    throw new DbUpdateConcurrencyException(
                        "تعداد یا مشخصات کالاهای سبد تغییر کرده است.");
                }
            }
            await using var validationScope = _scopeFactory.CreateAsyncScope();
            var cartService = (ShoppingCartService)validationScope.ServiceProvider
                .GetRequiredService<PooshakAhmadi.Application.ShoppingCart.Interfaces.IShoppingCartService>();
            var current = await cartService.ReadSaleQuoteAsync(db, cart, ct);
            if (!current.Matches(new SaleQuote(snapshot.Items.Select(item => item.CurrentQuote!).ToArray(), [])))
                throw new DbUpdateConcurrencyException("قیمت، موجودی یا صلاحیت خرید تغییر کرده است. سبد را بازبینی کنید.");
        }


        // ==========================================
        // Validate Fulfillment Results
        // ==========================================

        private static void ValidateFulfillmentItems(
            FulfillmentRequest request,
            FulfillmentResult fulfillment)
        {
            if (fulfillment.Items.Count !=
                request.Items.Count)
            {
                throw new InvalidOperationException(
                    "تعداد اقلام تأمین انبار با سبد خرید مطابقت ندارد.");
            }

            foreach (var item in request.Items)
            {
                var matches = fulfillment.Items
                    .Where(x =>
                        x.ProductVariantId ==
                        item.ProductVariantId)
                    .ToArray();

                if (matches.Length != 1)
                {
                    throw new InvalidOperationException(
                        "اطلاعات تنوع کالای تأمین‌شده نامعتبر است.");
                }

                var match = matches[0];

                if (match.WarehouseInventoryId <= 0 ||
                    match.RequestedQuantity != item.Quantity ||
                    match.AvailableQuantity < item.Quantity)
                {
                    throw new InvalidOperationException(
                        "موجودی انبار انتخاب‌شده معتبر نیست.");
                }
            }
        }
    }
}
