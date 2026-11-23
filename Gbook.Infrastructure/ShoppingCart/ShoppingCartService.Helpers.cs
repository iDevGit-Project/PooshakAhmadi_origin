using Gbook.Domain.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PooshakAhmadi.Application.Pricing;
using PooshakAhmadi.Application.ShoppingCart.DTOs;
using PooshakAhmadi.Domain.Entities;
using PooshakAhmadi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Infrastructure.ShoppingCart
{
    public sealed partial class ShoppingCartService
    {
        // ==========================================
        // Internal Cart Handle
        // ==========================================

        private sealed record CartHandle(
            int CartId,
            string? NewGuestToken,
            bool IsNew);


        // ==========================================
        // Validate Cart Access
        // ==========================================

        private static void ValidateAccess(
            CartAccessContext access)
        {
            ArgumentNullException.ThrowIfNull(access);

            if (access.CustomerId.HasValue)
            {
                if (access.CustomerId.Value <= 0)
                {
                    throw new ArgumentException(
                        "شناسه مشتری نامعتبر است.");
                }

                return;
            }

            if (!string.IsNullOrWhiteSpace(access.GuestToken))
            {
                ValidateGuestToken(access.GuestToken);
            }
        }


        // ==========================================
        // Validate Guest Token
        // ==========================================

        private static void ValidateGuestToken(
            string token)
        {
            if (string.IsNullOrWhiteSpace(token) ||
                token.Length != 64 ||
                !token.All(Uri.IsHexDigit))
            {
                throw new UnauthorizedAccessException(
                    "شناسه امنیتی سبد مهمان معتبر نیست.");
            }
        }


        // ==========================================
        // Generate Guest Token
        // ==========================================

        private static string GenerateGuestToken()
        {
            byte[] bytes =
                RandomNumberGenerator.GetBytes(32);

            return Convert.ToHexString(bytes);
        }


        // ==========================================
        // Hash Guest Token
        // ==========================================

        private static string HashGuestToken(
            string token)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(token);

            return Convert.ToHexString(
                SHA256.HashData(bytes));
        }


        // ==========================================
        // Validate Customer
        // ==========================================

        private static async Task ValidateCustomerAsync(
            ApplicationDbContext db,
            int customerId,
            CancellationToken ct)
        {
            bool exists = await db.Customers
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.Id == customerId &&
                        x.IsActive &&
                        !x.IsDeleted,
                    ct);

            if (!exists)
            {
                throw new InvalidOperationException(
                    "مشتری موردنظر فعال یا معتبر نیست.");
            }
        }


        // ==========================================
        // Validate Product Variant
        // ==========================================

        private static async Task ValidateProductVariantAsync(
            ApplicationDbContext db,
            int productVariantId,
            CancellationToken ct)
        {
            bool exists = await db.ProductVariants
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.Id == productVariantId &&
                        x.IsActive &&
                        !x.IsDeleted &&
                        x.Product.IsActive &&
                        !x.Product.IsDeleted,
                    ct);

            if (!exists)
            {
                throw new InvalidOperationException(
                    "محصول یا تنوع انتخاب‌شده فعال نیست.");
            }
        }


        // ==========================================
        // Check Available Stock
        // ==========================================

        private static async Task EnsureAvailableStockAsync(
            ApplicationDbContext db,
            int productVariantId,
            int requestedQuantity,
            CancellationToken ct)
        {
            long available = await db.WarehouseInventories
                .AsNoTracking()
                .Where(x =>
                    x.ProductVariantId == productVariantId &&

                    x.IsActive &&
                    !x.IsDeleted &&

                    x.AllowOnlineSales &&
                    x.AllowReservation &&

                    x.Warehouse.IsActive &&
                    !x.Warehouse.IsDeleted &&

                    x.Warehouse.OperationalStatus ==
                        WarehouseOperationalStatus.Operational &&

                    x.Warehouse.AllowOnlineSales &&
                    x.Warehouse.AllowStockOut &&
                    x.Warehouse.AllowReservation)
                .SumAsync(
                    x => (long)x.Stock - x.ReservedStock,
                    ct);

            if (available < requestedQuantity)
            {
                throw new InvalidOperationException(
                    "موجودی قابل فروش برای تعداد انتخاب‌شده کافی نیست.");
            }
        }


        // ==========================================
        // Find Active Cart
        // ==========================================

        private static async Task<CustomerShoppingCart?>
            FindCartAsync(
                ApplicationDbContext db,
                CartAccessContext access,
                CancellationToken ct)
        {
            if (access.CustomerId.HasValue)
            {
                return await db.CustomerShoppingCarts
                    .SingleOrDefaultAsync(
                        x =>
                            x.CustomerId ==
                                access.CustomerId.Value &&
                            x.Status ==
                                ShoppingCartStatus.Active &&
                            x.IsActive &&
                            !x.IsDeleted,
                        ct);
            }

            if (string.IsNullOrWhiteSpace(access.GuestToken))
            {
                return null;
            }

            string hash =
                HashGuestToken(access.GuestToken);

            return await db.CustomerShoppingCarts
                .SingleOrDefaultAsync(
                    x =>
                        x.GuestTokenHash == hash &&
                        x.CustomerId == null &&
                        x.Status ==
                            ShoppingCartStatus.Active &&
                        x.IsActive &&
                        !x.IsDeleted,
                    ct);
        }


        // ==========================================
        // Require Existing Cart
        // ==========================================

        private static async Task<CustomerShoppingCart>
            RequireCartAsync(
                ApplicationDbContext db,
                CartAccessContext access,
                CancellationToken ct)
        {
            var cart = await FindCartAsync(
                db,
                access,
                ct);

            return cart ??
                throw new KeyNotFoundException(
                    "سبد خرید فعال یافت نشد.");
        }


        // ==========================================
        // Get Or Create Cart Core
        // ==========================================

        private static async Task<CartHandle> EnsureCartAsync(
            ApplicationDbContext db,
            CartAccessContext access,
            CancellationToken ct)
        {
            if (access.CustomerId.HasValue)
            {
                await ValidateCustomerAsync(
                    db,
                    access.CustomerId.Value,
                    ct);
            }

            var existing = await FindCartAsync(
                db,
                access,
                ct);

            if (existing != null)
            {
                return new CartHandle(
                    existing.Id,
                    null,
                    false);
            }

            string? guestToken = null;

            string? guestHash = null;

            if (!access.CustomerId.HasValue)
            {
                guestToken = GenerateGuestToken();

                guestHash = HashGuestToken(guestToken);
            }

            var cart = new CustomerShoppingCart
            {
                CustomerId = access.CustomerId,

                GuestTokenHash = guestHash,

                Status = ShoppingCartStatus.Active,

                SalesChannel = SalesChannel.Cash,

                LastActivityAt = DateTime.UtcNow,

                IsActive = true,

                IsDeleted = false
            };

            db.CustomerShoppingCarts.Add(cart);

            await db.SaveChangesAsync(ct);

            return new CartHandle(
                cart.Id,
                guestToken,
                true);
        }


        // ==========================================
        // Validate RowVersion
        // ==========================================

        private static void ValidateRowVersion(
            byte[]? version)
        {
            if (version == null ||
                version.Length != 8)
            {
                throw new ArgumentException(
                    "نسخه معتبر رکورد سبد خرید الزامی است.");
            }
        }


        // ==========================================
        // Compare RowVersion
        // ==========================================

        private static void CheckRowVersion(
            byte[]? actual,
            byte[] expected)
        {
            if (actual == null ||
                !actual.SequenceEqual(expected))
            {
                throw new DbUpdateConcurrencyException(
                    "اطلاعات سبد خرید تغییر کرده است؛ " +
                    "مجدداً بارگذاری کنید.");
            }
        }


        // ==========================================
        // Read Cart Summary
        // ==========================================

        private async Task<CartSummaryResult>
            ReadSummaryAsync(
                int cartId,
                CancellationToken ct)
        {
            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var cart = await db.CustomerShoppingCarts
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.Id == cartId,
                    ct);

            if (cart == null)
            {
                throw new KeyNotFoundException(
                    "سبد خرید یافت نشد.");
            }

            var items = await db.CustomerShoppingCartItems
                .AsNoTracking()
                .Include(x => x.ProductVariant)
                    .ThenInclude(x => x.Product)
                .Where(x =>
                    x.CustomerShoppingCartId == cartId &&
                    x.IsActive &&
                    !x.IsDeleted)
                .OrderBy(x => x.Id)
                .ToListAsync(ct);

            var variantIds = items
                .Select(x => x.ProductVariantId)
                .Distinct()
                .ToArray();

            var attributes =
                new List<VariantAttributeValue>();

            if (variantIds.Length > 0)
            {
                attributes = await db.VariantAttributeValues
                    .AsNoTracking()
                    .Include(x => x.ProductAttribute)
                    .Include(x => x.ProductAttributeValue)
                    .Where(x =>
                        variantIds.Contains(x.ProductVariantId) &&
                        x.IsActive &&
                        !x.IsDeleted &&
                        x.ProductAttribute.IsActive &&
                        !x.ProductAttribute.IsDeleted &&
                        x.ProductAttributeValue.IsActive &&
                        !x.ProductAttributeValue.IsDeleted)
                    .ToListAsync(ct);
            }

            var priceService = scope.ServiceProvider
                .GetRequiredService<ISalesChannelPricingService>();

            var resultItems = new List<CartItemResult>();

            foreach (var item in items)
            {
                ct.ThrowIfCancellationRequested();

                var variant = item.ProductVariant;

                var product = variant.Product;

                var price = await priceService.GetPriceAsync(
                    product.Id,
                    variant.Id,
                    cart.SalesChannel,
                    ct);

                var itemAttributes = attributes
                    .Where(x =>
                        x.ProductVariantId == variant.Id)
                    .Select(x => new CartVariantAttributeResult
                    {
                        AttributeTitle =
                            x.ProductAttribute.Title,

                        ValueTitle =
                            x.ProductAttributeValue.Title,

                        HexColor =
                            x.ProductAttributeValue.HexColor
                    })
                    .ToList();

                bool priceValid =
                    price.CanSell &&
                    price.FinalPrice > 0 &&
                    price.ListPrice >= price.FinalPrice;

                bool available =
                    price.AvailableStock > 0;

                string? warning =
                    !available
                        ? "کالا ناموجود است."
                        : price.AvailableStock < item.Quantity
                            ? "موجودی برای تعداد انتخاب‌شده کافی نیست."
                            : !priceValid
                                ? price.Reason
                                : null;

                resultItems.Add(new CartItemResult
                {
                    CartItemId = item.Id,

                    ProductId = product.Id,

                    ProductVariantId = variant.Id,

                    ProductTitle = product.Title,

                    ProductSlug = product.Slug ?? string.Empty,

                    SKU = variant.SKU,

                    ImageUrl = product.ImageUrl,

                    Attributes = itemAttributes,

                    Quantity = item.Quantity,

                    AvailableStock =
                        price.AvailableStock,

                    IsAvailable = available,

                    UnitListPrice = price.ListPrice,

                    UnitFinalPrice =
                        priceValid
                            ? price.FinalPrice
                            : null,

                    IsPriceValid = priceValid,

                    WarningMessage = warning,

                    RowVersion =
                        item.RowVersion?.ToArray()
                });
            }

            bool allPricesValid =
                resultItems.All(x =>
                    x.IsPriceValid &&
                    x.LineFinalTotal.HasValue &&
                    x.LineOriginalTotal.HasValue);

            decimal? subtotal = allPricesValid
                ? resultItems.Sum(
                    x => x.LineOriginalTotal!.Value)
                : null;

            decimal? payable = allPricesValid
                ? resultItems.Sum(
                    x => x.LineFinalTotal!.Value)
                : null;

            decimal? discount =
                subtotal.HasValue &&
                payable.HasValue
                    ? Math.Max(
                        0m,
                        subtotal.Value - payable.Value)
                    : null;

            return new CartSummaryResult
            {
                CartId = cart.Id,

                CustomerId = cart.CustomerId,

                Status = cart.Status,

                SalesChannel = cart.SalesChannel,

                Items = resultItems,

                Subtotal = subtotal,

                TotalDiscount = discount,

                PayableAmount = payable,

                LastActivityAt = cart.LastActivityAt,

                PricesEvaluatedAt = DateTime.UtcNow,

                RowVersion = cart.RowVersion?.ToArray(),

                Message = allPricesValid
                    ? null
                    : "قیمت یا موجودی برخی اقلام نیازمند بررسی است."
            };
        }


        // ==========================================
        // Execute Atomic Cart Operations
        // ==========================================

        private async Task<T> ExecuteWriteAsync<T>(
            Func<ApplicationDbContext,
                 CancellationToken,
                 Task<T>> operation,
            CancellationToken ct)
        {
            await using var strategyScope =
                _scopeFactory.CreateAsyncScope();

            var strategyDb = strategyScope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var strategy =
                strategyDb.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync<T>(
                async () =>
                {
                    ct.ThrowIfCancellationRequested();

                    await using var scope =
                        _scopeFactory.CreateAsyncScope();

                    var db = scope.ServiceProvider
                        .GetRequiredService<ApplicationDbContext>();

                    await using var transaction =
                        await db.Database.BeginTransactionAsync(
                            IsolationLevel.Serializable,
                            ct);

                    var result = await operation(
                        db,
                        ct);

                    await transaction.CommitAsync(ct);

                    return result;
                });
        }
    }
}
