#nullable enable annotations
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

            var items = await SaleItems(db, cartId).OrderBy(x => x.Id).ToListAsync(ct);
            var (quote, prices) = await EvaluateSalesAsync(db, cart, items, ct);
            var quotes = quote.Lines.ToDictionary(q => q.Line.Id);
            var variantIds = items.Where(i => i.ProductVariantId.HasValue)
                .Select(i => i.ProductVariantId!.Value).Distinct().ToArray();
            var attributes = await db.VariantAttributeValues.AsNoTracking()
                .Include(a => a.ProductAttribute).Include(a => a.ProductAttributeValue)
                .Where(a => variantIds.Contains(a.ProductVariantId) && a.IsActive &&
                    a.ProductAttribute.IsActive && a.ProductAttributeValue.IsActive)
                .ToListAsync(ct);
            var resultItems = new List<CartItemResult>();
            foreach (var item in items)
            {
                var product = item.ProductVariant?.Product ?? item.SalePack?.Product;
                quotes.TryGetValue(item.Id, out var line);
                var issues = quote.Issues.Where(i => i.LineId == item.Id).Select(i => i.Message).Distinct().ToArray();
                var attrs = attributes.Where(a => a.ProductVariantId == item.ProductVariantId)
                    .Select(a => new CartVariantAttributeResult
                    {
                        AttributeTitle = a.ProductAttribute.Title,
                        ValueTitle = a.ProductAttributeValue.Title,
                        HexColor = a.ProductAttributeValue.HexColor
                    }).ToList();
                var available = line != null && issues.Length == 0;
                decimal? unitListPrice = line?.UnitPrice;
                if (line != null && item.SaleMode == SaleMode.Retail)
                    unitListPrice = prices[item.ProductVariantId!.Value].ListPrice;
                resultItems.Add(new CartItemResult
                {
                    CartItemId = item.Id,
                    ProductId = product?.Id ?? 0,
                    ProductVariantId = item.ProductVariantId ?? 0,
                    SaleMode = item.SaleMode,
                    SalePackId = item.SalePackId,
                    ProductTitle = item.SalePack?.Title ?? product?.Title ?? "کالای ناموجود",
                    ProductSlug = product?.Slug ?? string.Empty,
                    SKU = item.ProductVariant?.SKU ?? string.Empty,
                    ImageUrl = product?.ImageUrl,
                    Attributes = attrs,
                    Quantity = item.Quantity,
                    IsAvailable = available,
                    AvailableStock = item.ProductVariantId is int sku && prices.TryGetValue(sku, out var price)
                        ? price.AvailableStock : available ? item.Quantity : 0,
                    PhysicalItems = line?.Items ?? Array.Empty<PooshakAhmadi.Application.ShoppingCart.PhysicalSaleItem>(),
                    ConversionRetailPrice = item.SaleMode == SaleMode.Wholesale && product?.RetailSaleEnabled == true &&
                        item.ProductVariantId is int conversionSku && prices.TryGetValue(conversionSku, out var retailPrice) && retailPrice.CanSell
                        ? retailPrice.RetailFinalPrice : null,
                    UnitListPrice = unitListPrice,
                    UnitFinalPrice = line?.UnitPrice,
                    IsPriceValid = available && unitListPrice >= line?.UnitPrice,
                    WarningMessage = issues.Length > 0 ? string.Join(" ", issues) : null,
                    RowVersion = item.RowVersion?.ToArray()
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
