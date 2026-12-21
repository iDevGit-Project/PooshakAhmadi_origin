#nullable enable annotations
using Gbook.Domain.Context;
using Gbook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Application.ShoppingCart.DTOs;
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
        // Find Existing Checkout Order
        // ==========================================

        private static async Task<Order?>
            FindExistingCheckoutOrderAsync(
                ApplicationDbContext db,
                Guid checkoutOperationId,
                CartAccessContext access,
                CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(db);
            ArgumentNullException.ThrowIfNull(access);

            if (checkoutOperationId == Guid.Empty)
            {
                throw new ArgumentException(
                    "شناسه عملیات Checkout معتبر نیست.");
            }

            // ======================================
            // Locate Existing Order
            // ======================================

            var order = await db.Orders
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.CheckoutOperationId ==
                         checkoutOperationId,
                    ct);

            if (order == null)
            {
                return null;
            }

            // ======================================
            // Validate Registered Customer
            // ======================================

            if (access.CustomerId.HasValue)
            {
                if (access.CustomerId.Value <= 0 ||
                    order.CustomerId != access.CustomerId.Value)
                {
                    throw new UnauthorizedAccessException(
                        "دسترسی به سفارش موردنظر مجاز نیست.");
                }

                return order;
            }

            // ======================================
            // Validate Guest Token
            // ======================================

            if (string.IsNullOrWhiteSpace(access.GuestToken))
            {
                throw new UnauthorizedAccessException(
                    "شناسه امنیتی سبد مهمان موجود نیست.");
            }

            if (!order.CustomerShoppingCartId.HasValue)
            {
                throw new UnauthorizedAccessException(
                    "مالکیت سفارش مهمان قابل تأیید نیست.");
            }

            // ======================================
            // Guest Token Format
            // ======================================

            string token = access.GuestToken;

            if (token.Length != 64 ||
                !token.All(Uri.IsHexDigit))
            {
                throw new UnauthorizedAccessException(
                    "شناسه امنیتی مهمان معتبر نیست.");
            }

            // ======================================
            // Calculate Guest Token Hash
            // ======================================

            string guestTokenHash = Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(token)));

            // ======================================
            // Verify Guest Cart Ownership
            // ======================================

            bool ownsCart = await db.CustomerShoppingCarts
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.Id == order.CustomerShoppingCartId.Value &&
                        x.CustomerId == null &&
                        x.GuestTokenHash == guestTokenHash,
                    ct);

            if (!ownsCart)
            {
                throw new UnauthorizedAccessException(
                    "مالکیت سفارش مهمان تأیید نشد.");
            }

            return order;
        }
    }
}
