#nullable enable annotations
using Gbook.Domain.Context;
using Gbook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PooshakAhmadi.Application.Orders.DTOs;
using PooshakAhmadi.Application.ShoppingCart;
using PooshakAhmadi.Application.ShoppingCart.DTOs;
using PooshakAhmadi.Application.ShoppingCart.Interfaces;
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
        // Internal Checkout Snapshot
        // ==========================================

        private sealed record CheckoutSnapshot
        {
            public int CartId { get; init; }

            public int? CustomerId { get; init; }

            public SalesChannel SalesChannel { get; init; }

            public decimal Subtotal { get; init; }

            public decimal Discount { get; init; }

            public decimal PayableAmount { get; init; }

            public byte[] CartRowVersion { get; init; }
                = Array.Empty<byte>();

            public IReadOnlyList<CartItemResult> Items
            { get; init; } = Array.Empty<CartItemResult>();
        }


        // ==========================================
        // Build Validated Checkout Snapshot
        // ==========================================

        private async Task<CheckoutSnapshot>
            BuildCheckoutSnapshotAsync(
                CreateOrderRequest request,
                CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(request);

            // ======================================
            // Validate Checkout Operation ID
            // ======================================

            if (request.CheckoutOperationId == Guid.Empty)
            {
                throw new ArgumentException(
                    "شناسه عملیات Checkout الزامی است.");
            }

            // ======================================
            // Validate Cart Access
            // ======================================

            if (request.CartAccess == null)
            {
                throw new ArgumentException(
                    "اطلاعات دسترسی به سبد خرید الزامی است.");
            }

            if (request.CartAccess.CustomerId.HasValue &&
                request.CartAccess.CustomerId.Value <= 0)
            {
                throw new ArgumentException(
                    "شناسه مشتری معتبر نیست.");
            }

            // ======================================
            // Validate Expected RowVersion
            // ======================================

            if (request.ExpectedCartRowVersion == null ||
                request.ExpectedCartRowVersion.Length != 8)
            {
                throw new ArgumentException(
                    "نسخه معتبر سبد خرید الزامی است.");
            }

            // ======================================
            // Resolve Shopping Cart Service
            // ======================================

            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var cartService = scope.ServiceProvider
                .GetRequiredService<IShoppingCartService>();

            // ======================================
            // Get Current Shopping Cart
            // ======================================

            var cart = await cartService.GetCartAsync(
                request.CartAccess,
                ct);

            if (cart == null)
            {
                throw new InvalidOperationException(
                    "سبد خرید فعال یافت نشد.");
            }

            // ======================================
            // Validate Cart Ownership
            // ======================================

            if (cart.CustomerId !=
                request.CartAccess.CustomerId)
            {
                throw new UnauthorizedAccessException(
                    "مالکیت سبد خرید معتبر نیست.");
            }

            // ======================================
            // Validate Checkout Availability
            // ======================================

            if (!cart.CanProceedToCheckout)
            {
                throw new InvalidOperationException(
                    "سبد خرید برای ثبت سفارش آماده نیست.");
            }

            // ======================================
            // Validate Sales Channel
            // ======================================

            if (cart.SalesChannel != SalesChannel.Cash)
            {
                throw new InvalidOperationException(
                    "در نسخه فعلی، فقط پرداخت نقدی فعال است.");
            }

            // ======================================
            // Validate Cart Concurrency
            // ======================================

            if (cart.RowVersion == null ||
                !cart.RowVersion.SequenceEqual(
                    request.ExpectedCartRowVersion))
            {
                throw new DbUpdateConcurrencyException(
                    "سبد خرید تغییر کرده است. " +
                    "لطفاً اطلاعات آن را مجدداً بارگذاری کنید.");
            }

            // ======================================
            // Validate Financial Summary
            // ======================================

            if (!cart.Subtotal.HasValue ||
                !cart.TotalDiscount.HasValue ||
                !cart.PayableAmount.HasValue)
            {
                throw new InvalidOperationException(
                    "مبالغ سبد خرید معتبر نیستند.");
            }

            if (cart.Subtotal.Value < 0 ||
                cart.TotalDiscount.Value < 0 ||
                cart.PayableAmount.Value <= 0)
            {
                throw new InvalidOperationException(
                    "مقادیر مالی سبد خرید نامعتبر هستند.");
            }

            if (cart.Subtotal.Value -
                cart.TotalDiscount.Value !=
                cart.PayableAmount.Value)
            {
                throw new InvalidOperationException(
                    "مجموع مبالغ سبد خرید ناسازگار است.");
            }

            // ======================================
            // Validate Cart Items
            // ======================================

            if (cart.Items == null ||
                cart.Items.Count == 0)
            {
                throw new InvalidOperationException(
                    "سبد خرید فاقد کالا است.");
            }

            var currentQuote = new SaleQuote(cart.Items.Select(item => item.CurrentQuote!).ToArray(), []);
            if (request.ConfirmedLines == null || request.ConfirmedLines.Any(line => line == null || line.Items == null) ||
                !currentQuote.Matches(new SaleQuote(request.ConfirmedLines.OrderBy(line => line.Line.Id).ToArray(), [])))
            {
                throw new DbUpdateConcurrencyException(
                    "قیمت یا ترکیب سفارش تغییر کرده است. جزئیات جدید سبد را بازبینی و تأیید کنید.");
            }

            // ======================================
            // Build Snapshot
            // ======================================

            return new CheckoutSnapshot
            {
                CartId = cart.CartId,

                CustomerId = cart.CustomerId,

                SalesChannel = cart.SalesChannel,

                Subtotal = cart.Subtotal.Value,

                Discount = cart.TotalDiscount.Value,

                PayableAmount = cart.PayableAmount.Value,

                CartRowVersion =
                    cart.RowVersion.ToArray(),

                Items = cart.Items.ToArray()
            };
        }


        // ==========================================
        // Validate Recipient Information
        // ==========================================

        private static void ValidateRecipient(
            OrderRecipientRequest recipient)
        {
            ArgumentNullException.ThrowIfNull(recipient);

            // ======================================
            // Validate Full Name
            // ======================================

            if (string.IsNullOrWhiteSpace(recipient.FullName) ||
                recipient.FullName.Trim().Length < 3 ||
                recipient.FullName.Length > 200)
            {
                throw new ArgumentException(
                    "نام گیرنده سفارش معتبر نیست.");
            }

            // ======================================
            // Validate Mobile Number
            // ======================================

            if (string.IsNullOrWhiteSpace(
                    recipient.MobileNumber) ||
                recipient.MobileNumber.Length > 20)
            {
                throw new ArgumentException(
                    "شماره همراه گیرنده معتبر نیست.");
            }
        }


        // ==========================================
        // Validate Shipping Address
        // ==========================================

        private static void ValidateShippingAddress(
            OrderShippingAddressRequest address)
        {
            ArgumentNullException.ThrowIfNull(address);

            // ======================================
            // Existing Customer Address
            // ======================================

            if (address.CustomerAddressId.HasValue)
            {
                if (address.CustomerAddressId.Value <= 0)
                {
                    throw new ArgumentException(
                        "شناسه آدرس انتخاب‌شده نامعتبر است.");
                }

                return;
            }

            // ======================================
            // Required Address Information
            // ======================================

            if (string.IsNullOrWhiteSpace(address.Country) ||
                string.IsNullOrWhiteSpace(address.Province) ||
                string.IsNullOrWhiteSpace(address.City) ||
                string.IsNullOrWhiteSpace(address.AddressLine))
            {
                throw new ArgumentException(
                    "اطلاعات آدرس ارسال سفارش کامل نیست.");
            }

            // ======================================
            // Validate Address Length
            // ======================================

            if (address.Country.Length > 100 ||
                address.Province.Length > 100 ||
                address.City.Length > 100 ||
                address.AddressLine.Length > 1000 ||
                address.PostalCode?.Length > 10)
            {
                throw new ArgumentException(
                    "طول اطلاعات آدرس سفارش نامعتبر است.");
            }
        }


        // ==========================================
        // Resolve Shipping Address
        // ==========================================

        private static async Task<OrderShippingAddressRequest>
            ResolveShippingAddressAsync(
                ApplicationDbContext db,
                int? customerId,
                OrderShippingAddressRequest request,
                CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(db);

            ValidateShippingAddress(request);

            // ======================================
            // New Address / Guest Checkout
            // ======================================

            if (!request.CustomerAddressId.HasValue)
            {
                return request;
            }

            // ======================================
            // Customer Authentication
            // ======================================

            if (!customerId.HasValue)
            {
                throw new UnauthorizedAccessException(
                    "انتخاب آدرس ذخیره‌شده برای " +
                    "مشتری مهمان مجاز نیست.");
            }

            // ======================================
            // Find Customer Address
            // ======================================

            var address = await db.CustomerAddresses
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            request.CustomerAddressId.Value &&
                        x.CustomerId ==
                            customerId.Value &&
                        x.IsActive &&
                        !x.IsDeleted,
                    ct);

            if (address == null)
            {
                throw new UnauthorizedAccessException(
                    "آدرس انتخاب‌شده متعلق به مشتری نیست.");
            }

            // ======================================
            // Return Trusted Address Snapshot
            // ======================================

            return new OrderShippingAddressRequest
            {
                CustomerAddressId = address.Id,

                Country = address.Country,

                Province = address.Province,

                City = address.City,

                AddressLine = address.AddressLine,

                PostalCode = address.PostalCode
            };
        }


        // ==========================================
        // Generate Unique Order Number
        // ==========================================

        private static string GenerateOrderNumber()
        {
            string date =
                DateTime.UtcNow.ToString("yyyyMMdd");

            string random = Convert.ToHexString(
                RandomNumberGenerator.GetBytes(8));

            return $"PA-ORD-{date}-{random}";
        }


        // ==========================================
        // Build Stable Reservation Group ID
        // ==========================================

        private static Guid BuildReservationGroupId(
            Guid checkoutOperationId)
        {
            if (checkoutOperationId == Guid.Empty)
            {
                throw new ArgumentException(
                    "شناسه Checkout معتبر نیست.");
            }

            byte[] source = Encoding.UTF8.GetBytes(
                "PA-RESERVATION-" +
                checkoutOperationId.ToString("N"));

            byte[] hash = SHA256.HashData(source);

            return new Guid(hash.AsSpan(0, 16));
        }


        // ==========================================
        // Build Order Items
        // ==========================================

        private static List<OrderItem> BuildOrderItems(
            CheckoutSnapshot snapshot)
        {
            ArgumentNullException.ThrowIfNull(snapshot);

            var result = new List<OrderItem>();

            // ======================================
            // Process Shopping Cart Items
            // ======================================

            foreach (var item in snapshot.Items)
            {
                // ==================================
                // Validate Item Pricing
                // ==================================

                if (!item.UnitListPrice.HasValue ||
                    !item.UnitFinalPrice.HasValue ||
                    !item.IsPriceValid ||
                    !item.HasSufficientStock)
                {
                    throw new InvalidOperationException(
                        $"قیمت یا موجودی کالای " +
                        $"«{item.ProductTitle}» معتبر نیست.");
                }

                decimal listPrice =
                    item.UnitListPrice.Value;

                decimal finalPrice =
                    item.UnitFinalPrice.Value;

                decimal discount =
                    listPrice - finalPrice;

                // ==================================
                // Validate Financial Values
                // ==================================

                if (listPrice <= 0 ||
                    finalPrice <= 0 ||
                    discount < 0 ||
                    item.Quantity <= 0 ||
                    (item.SaleMode != SaleMode.Pack && item.Quantity > 100))
                {
                    throw new InvalidOperationException(
                        "مقادیر مالی یا تعداد کالا نامعتبر است.");
                }

                // ==================================
                // Validate Product Identifiers
                // ==================================

                if (item.ProductId <= 0 ||
                    (item.SaleMode != SaleMode.Pack && item.ProductVariantId <= 0))
                {
                    throw new InvalidOperationException(
                        "شناسه محصول یا تنوع کالا نامعتبر است.");
                }

                // ==================================
                // Calculate Line Financial Snapshot
                // ==================================

                decimal lineSubtotal =
                    listPrice * item.Quantity;

                decimal lineDiscount =
                    discount * item.Quantity;

                decimal lineTotal =
                    finalPrice * item.Quantity;

                // ==================================
                // Create Order Item Snapshot
                // ==================================

                result.Add(new OrderItem
                {
                    // ==================================
                    // Product Identification
                    // ==================================

                    ProductId = item.ProductId,

                    ProductVariantId = item.SaleMode == SaleMode.Pack ? null : item.ProductVariantId,
                    SaleMode = item.SaleMode,
                    PackTitle = item.SaleMode == SaleMode.Pack ? item.ProductTitle : null,

                    // ==================================
                    // Product Snapshot
                    // ==================================

                    ProductTitle = item.ProductTitle,

                    SKU = item.SKU,

                    // ==================================
                    // Variant Attributes Snapshot
                    // ==================================

                    ColorTitle = GetVariantAttribute(
                        item,
                        "رنگ",
                        "Color"),

                    SizeTitle = GetVariantAttribute(
                        item,
                        "سایز",
                        "اندازه",
                        "Size"),

                    // ==================================
                    // Quantity
                    // ==================================

                    Quantity = item.Quantity,

                    // ==================================
                    // Unit Financial Snapshot
                    // ==================================

                    UnitListPrice = listPrice,

                    UnitDiscountAmount = discount,

                    Price = finalPrice,

                    // ==================================
                    // Line Financial Snapshot
                    // ==================================

                    LineSubtotal = lineSubtotal,

                    LineDiscountAmount = lineDiscount,

                    LineTotal = lineTotal,

                    // ==================================
                    // Entity Lifecycle
                    // ==================================

                    IsActive = true,

                    IsDeleted = false
                });
            }

            return result;
        }


        // ==========================================
        // Get Variant Attribute Snapshot
        // ==========================================

        private static string? GetVariantAttribute(
            CartItemResult item,
            params string[] names)
        {
            ArgumentNullException.ThrowIfNull(item);

            if (item.Attributes == null ||
                item.Attributes.Count == 0)
            {
                return null;
            }

            return item.Attributes
                .FirstOrDefault(x =>
                    names.Any(name =>
                        string.Equals(
                            x.AttributeTitle?.Trim(),
                            name,
                            StringComparison.OrdinalIgnoreCase)))
                ?.ValueTitle;
        }


        // ==========================================
        // Validate Financial Snapshot
        // ==========================================

        private static void ValidateFinancialSnapshot(
            CheckoutSnapshot snapshot,
            IReadOnlyCollection<OrderItem> orderItems)
        {
            ArgumentNullException.ThrowIfNull(snapshot);
            ArgumentNullException.ThrowIfNull(orderItems);

            // ======================================
            // Validate Order Items
            // ======================================

            if (orderItems.Count == 0)
            {
                throw new InvalidOperationException(
                    "ثبت سفارش بدون کالا مجاز نیست.");
            }

            // ======================================
            // Calculate Order Financial Totals
            // ======================================

            decimal subtotal = orderItems.Sum(
                x => x.LineSubtotal);

            decimal discount = orderItems.Sum(
                x => x.LineDiscountAmount);

            decimal payable = orderItems.Sum(
                x => x.LineTotal);

            // ======================================
            // Validate Against Shopping Cart
            // ======================================

            if (subtotal != snapshot.Subtotal ||
                discount != snapshot.Discount ||
                payable != snapshot.PayableAmount)
            {
                throw new InvalidOperationException(
                    "مبالغ سفارش با سبد خرید " +
                    "معتبر مطابقت ندارند.");
            }

            // ======================================
            // Validate Financial Limits
            // ======================================

            if (subtotal <= 0 ||
                discount < 0 ||
                discount > subtotal ||
                payable <= 0)
            {
                throw new InvalidOperationException(
                    "مقادیر مالی سفارش نامعتبر هستند.");
            }

            // ======================================
            // Validate Financial Formula
            // ======================================

            if (subtotal - discount != payable)
            {
                throw new InvalidOperationException(
                    "محاسبات مالی سفارش ناسازگار است.");
            }
        }
    }
}
