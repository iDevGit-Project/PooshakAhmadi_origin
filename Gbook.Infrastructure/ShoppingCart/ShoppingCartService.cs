#nullable enable annotations
using Gbook.Domain.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PooshakAhmadi.Application.ShoppingCart.DTOs;
using PooshakAhmadi.Application.ShoppingCart.Interfaces;
using PooshakAhmadi.Domain.Entities;
using PooshakAhmadi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Infrastructure.ShoppingCart
{
    public sealed partial class ShoppingCartService
        : IShoppingCartService
    {
        // ==========================================
        // Dependencies
        // ==========================================

        private readonly IServiceScopeFactory _scopeFactory;

        private const int MaxItemQuantity = 100;


        // ==========================================
        // Constructor
        // ==========================================

        public ShoppingCartService(
            IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }


        // ==========================================
        // Get Or Create Cart
        // ==========================================

        public async Task<CartSessionResult> GetOrCreateCartAsync(
            CartAccessContext access,
            CancellationToken cancellationToken = default)
        {
            ValidateAccess(access);

            var handle = await ExecuteWriteAsync(
                async (db, ct) =>
                {
                    return await EnsureCartAsync(
                        db,
                        access,
                        ct);
                },
                cancellationToken);

            var summary = await ReadSummaryAsync(
                handle.CartId,
                cancellationToken);

            return new CartSessionResult
            {
                Cart = summary,

                NewGuestToken = handle.NewGuestToken,

                IsNewCart = handle.IsNew
            };
        }


        // ==========================================
        // Get Existing Cart
        // ==========================================

        public async Task<CartSummaryResult?> GetCartAsync(
            CartAccessContext access,
            CancellationToken cancellationToken = default)
        {
            ValidateAccess(access);

            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var cart = await FindCartAsync(
                db,
                access,
                cancellationToken);

            if (cart == null)
            {
                return null;
            }

            return await ReadSummaryAsync(
                cart.Id,
                cancellationToken);
        }


        // ==========================================
        // Add Item
        // ==========================================

        public async Task<CartSessionResult> AddItemAsync(
            CartAccessContext access,
            AddCartItemRequest request,
            CancellationToken cancellationToken = default)
        {
            ValidateAccess(access);

            ArgumentNullException.ThrowIfNull(request);

            var isPack = request.SaleMode == SaleMode.Pack;
            if (!Enum.IsDefined(request.SaleMode) || request.Quantity <= 0 ||
                (isPack ? request.SalePackId is not > 0 || request.ProductVariantId != 0
                    : request.ProductVariantId <= 0 || request.SalePackId.HasValue || request.Quantity > MaxItemQuantity))
            {
                throw new ArgumentException(
                    "شناسه یا تعداد کالای انتخاب‌شده نامعتبر است.");
            }

            var handle = await ExecuteWriteAsync(
                async (db, ct) =>
                {
                    if (!isPack) await ValidateProductVariantAsync(db, request.ProductVariantId, ct);
                    if (isPack && !await db.ProductSalePacks.AnyAsync(p =>
                        p.Id == request.SalePackId && p.IsActive && p.Product.IsActive, ct))
                        throw new InvalidOperationException("پک انتخاب‌شده قابل فروش نیست.");
                    if (request.SaleMode == SaleMode.Wholesale &&
                        !await IsWholesaleBuyerAsync(db, access.CustomerId, ct))
                        throw new UnauthorizedAccessException("صلاحیت خرید عمده تأیید نشده است.");

                    var cartHandle = await EnsureCartAsync(
                        db,
                        access,
                        ct);

                    var cart = await db.CustomerShoppingCarts
                        .SingleAsync(
                            x => x.Id == cartHandle.CartId,
                            ct);

                    int? variantId = isPack ? null : request.ProductVariantId;
                    var item = await db.CustomerShoppingCartItems
                        .IgnoreQueryFilters()
                        .SingleOrDefaultAsync(
                            x =>
                                x.CustomerShoppingCartId == cart.Id &&
                                x.ProductVariantId == variantId &&
                                x.SalePackId == request.SalePackId &&
                                x.SaleMode == request.SaleMode,
                            ct);

                    int existingQuantity =
                        item != null &&
                        item.IsActive &&
                        !item.IsDeleted
                            ? item.Quantity
                            : 0;

                    long requestedQuantity =
                        (long)existingQuantity + request.Quantity;

                    if (requestedQuantity > (isPack ? int.MaxValue : MaxItemQuantity))
                    {
                        throw new InvalidOperationException(
                            "تعداد کالا از سقف مجاز سبد خرید بیشتر است.");
                    }



                    DateTime now = DateTime.UtcNow;

                    if (item == null)
                    {
                        item = new CustomerShoppingCartItem
                        {
                            CustomerShoppingCartId = cart.Id,

                            ProductVariantId = variantId,
                            SalePackId = request.SalePackId,
                            SaleMode = request.SaleMode,

                            Quantity = request.Quantity,

                            AddedAt = now,

                            IsActive = true,

                            IsDeleted = false
                        };

                        db.CustomerShoppingCartItems.Add(item);
                    }
                    else
                    {
                        // Restore archived item if necessary.

                        item.IsActive = true;

                        item.IsDeleted = false;

                        item.DeletedAt = null;

                        item.Quantity = (int)requestedQuantity;

                        item.LastQuantityUpdateAt = now;
                    }

                    cart.LastActivityAt = now;

                    await db.SaveChangesAsync(ct);
                    await ValidateSaleQuantityAsync(db, cart, item.Id, ct);
                    return cartHandle;
                },
                cancellationToken);

            return new CartSessionResult
            {
                Cart = await ReadSummaryAsync(
                    handle.CartId,
                    cancellationToken),

                NewGuestToken = handle.NewGuestToken,

                IsNewCart = handle.IsNew
            };
        }


        // ==========================================
        // Update Item Quantity
        // ==========================================

        public async Task<CartSummaryResult>
            UpdateItemQuantityAsync(
                CartAccessContext access,
                UpdateCartItemQuantityRequest request,
                CancellationToken cancellationToken = default)
        {
            ValidateAccess(access);

            ArgumentNullException.ThrowIfNull(request);

            if (request.CartItemId <= 0 || request.Quantity <= 0)
            {
                throw new ArgumentException(
                    "تعداد یا شناسه ردیف سبد خرید نامعتبر است.");
            }

            ValidateRowVersion(request.ExpectedRowVersion);

            int cartId = await ExecuteWriteAsync(
                async (db, ct) =>
                {
                    var cart = await RequireCartAsync(
                        db,
                        access,
                        ct);

                    var item = await db.CustomerShoppingCartItems
                        .SingleOrDefaultAsync(
                            x =>
                                x.Id == request.CartItemId &&
                                x.CustomerShoppingCartId == cart.Id &&
                                x.IsActive &&
                                !x.IsDeleted,
                            ct);

                    if (item == null)
                    {
                        throw new KeyNotFoundException(
                            "ردیف موردنظر در سبد خرید یافت نشد.");
                    }

                    CheckRowVersion(
                        item.RowVersion,
                        request.ExpectedRowVersion);

                    if (item.SaleMode != SaleMode.Pack && request.Quantity > MaxItemQuantity)
                        throw new ArgumentException("تعداد کالا از سقف مجاز سبد خرید بیشتر است.");
                    var increased = request.Quantity > item.Quantity;

                    if (item.Quantity != request.Quantity)
                    {
                        item.Quantity = request.Quantity;

                        item.LastQuantityUpdateAt =
                            DateTime.UtcNow;

                        cart.LastActivityAt =
                            DateTime.UtcNow;

                        await db.SaveChangesAsync(ct);
                    if (increased) await ValidateSaleQuantityAsync(db, cart, item.Id, ct);
                    }

                    return cart.Id;
                },
                cancellationToken);

            return await ReadSummaryAsync(
                cartId,
                cancellationToken);
        }


        // ==========================================
        // Remove Item (Soft Delete)
        // ==========================================

        public async Task<CartSummaryResult> RemoveItemAsync(
            CartAccessContext access,
            RemoveCartItemRequest request,
            CancellationToken cancellationToken = default)
        {
            ValidateAccess(access);

            ArgumentNullException.ThrowIfNull(request);

            if (request.CartItemId <= 0)
            {
                throw new ArgumentException(
                    "شناسه ردیف سبد خرید نامعتبر است.");
            }

            ValidateRowVersion(request.ExpectedRowVersion);

            int cartId = await ExecuteWriteAsync(
                async (db, ct) =>
                {
                    var cart = await RequireCartAsync(
                        db,
                        access,
                        ct);

                    var item = await db.CustomerShoppingCartItems
                        .SingleOrDefaultAsync(
                            x =>
                                x.Id == request.CartItemId &&
                                x.CustomerShoppingCartId == cart.Id &&
                                x.IsActive &&
                                !x.IsDeleted,
                            ct);

                    if (item == null)
                    {
                        throw new KeyNotFoundException(
                            "کالای موردنظر در سبد خرید یافت نشد.");
                    }

                    CheckRowVersion(
                        item.RowVersion,
                        request.ExpectedRowVersion);

                    item.IsDeleted = true;

                    item.IsActive = false;

                    cart.LastActivityAt =
                        DateTime.UtcNow;

                    await db.SaveChangesAsync(ct);

                    return cart.Id;
                },
                cancellationToken);

            return await ReadSummaryAsync(
                cartId,
                cancellationToken);
        }


        // ==========================================
        // Change Sales Channel
        // ==========================================

        public async Task<CartSummaryResult>
            ChangeSalesChannelAsync(
                CartAccessContext access,
                ChangeCartSalesChannelRequest request,
                CancellationToken cancellationToken = default)
        {
            ValidateAccess(access);

            ArgumentNullException.ThrowIfNull(request);

            if (!Enum.IsDefined(
                typeof(SalesChannel),
                request.SalesChannel))
            {
                throw new ArgumentException(
                    "کانال فروش انتخاب‌شده معتبر نیست.");
            }

            ValidateRowVersion(
                request.ExpectedCartRowVersion);

            int cartId = await ExecuteWriteAsync(
                async (db, ct) =>
                {
                    var cart = await RequireCartAsync(
                        db,
                        access,
                        ct);

                    CheckRowVersion(
                        cart.RowVersion,
                        request.ExpectedCartRowVersion);

                    if (cart.SalesChannel !=
                        request.SalesChannel)
                    {
                        cart.SalesChannel =
                            request.SalesChannel;

                        cart.LastActivityAt =
                            DateTime.UtcNow;

                        await db.SaveChangesAsync(ct);
                    }

                    return cart.Id;
                },
                cancellationToken);

            return await ReadSummaryAsync(
                cartId,
                cancellationToken);
        }


        // ==========================================
        // Merge Guest Cart Into Customer Cart
        // ==========================================

        public async Task<CartSummaryResult> MergeGuestCartAsync(
            int authenticatedCustomerId,
            string guestToken,
            CancellationToken cancellationToken = default)
        {
            if (authenticatedCustomerId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(authenticatedCustomerId));
            }

            ValidateGuestToken(guestToken);

            int cartId = await ExecuteWriteAsync(
                async (db, ct) =>
                {
                    await ValidateCustomerAsync(
                        db,
                        authenticatedCustomerId,
                        ct);

                    string guestHash =
                        HashGuestToken(guestToken);

                    var guestCart = await db.CustomerShoppingCarts
                        .SingleOrDefaultAsync(
                            x =>
                                x.GuestTokenHash == guestHash &&
                                x.CustomerId == null &&
                                x.Status ==
                                    ShoppingCartStatus.Active,
                            ct);

                    var customerCart =
                        await db.CustomerShoppingCarts
                            .SingleOrDefaultAsync(
                                x =>
                                    x.CustomerId ==
                                        authenticatedCustomerId &&
                                    x.Status ==
                                        ShoppingCartStatus.Active,
                                ct);

                    // Guest cart may have already been merged.

                    if (guestCart == null)
                    {
                        if (customerCart == null)
                        {
                            var handle = await EnsureCartAsync(
                                db,
                                CartAccessContext.ForCustomer(
                                    authenticatedCustomerId),
                                ct);

                            return handle.CartId;
                        }

                        return customerCart.Id;
                    }

                    // No existing customer cart:
                    // transfer ownership without duplicating items.

                    if (customerCart == null)
                    {
                        guestCart.CustomerId =
                            authenticatedCustomerId;

                        guestCart.GuestTokenHash = null;

                        guestCart.LastActivityAt =
                            DateTime.UtcNow;

                        await db.SaveChangesAsync(ct);

                        return guestCart.Id;
                    }

                    var guestItems =
                        await db.CustomerShoppingCartItems
                            .Where(x =>
                                x.CustomerShoppingCartId ==
                                    guestCart.Id &&
                                x.IsActive &&
                                !x.IsDeleted)
                            .OrderBy(x => x.Id)
                            .ToListAsync(ct);

                    var merged = new List<CustomerShoppingCartItem>();
                    foreach (var guestItem in guestItems)
                    {
                        var targetItem =
                            await db.CustomerShoppingCartItems
                                .IgnoreQueryFilters()
                                .SingleOrDefaultAsync(
                                    x =>
                                        x.CustomerShoppingCartId ==
                                            customerCart.Id &&
                                        x.ProductVariantId == guestItem.ProductVariantId &&
                                        x.SalePackId == guestItem.SalePackId &&
                                        x.SaleMode == guestItem.SaleMode,
                                    ct);

                        int currentQuantity =
                            targetItem != null &&
                            targetItem.IsActive &&
                            !targetItem.IsDeleted
                                ? targetItem.Quantity
                                : 0;

                        long totalQuantity =
                            (long)currentQuantity +
                            guestItem.Quantity;

                        if (totalQuantity > (guestItem.SaleMode == SaleMode.Pack ? int.MaxValue : MaxItemQuantity))
                        {
                            throw new InvalidOperationException(
                                "تعداد کالا پس از ادغام از سقف مجاز بیشتر می‌شود.");
                        }

                        if (guestItem.SaleMode == SaleMode.Wholesale)
                            throw new InvalidOperationException("انتقال ردیف عمده از سبد مهمان مجاز نیست.");

                        if (targetItem == null)
                        {
                            targetItem =
                                new CustomerShoppingCartItem
                                {
                                    CustomerShoppingCartId =
                                        customerCart.Id,

                                    ProductVariantId = guestItem.ProductVariantId,
                                    SalePackId = guestItem.SalePackId,
                                    SaleMode = guestItem.SaleMode,

                                    Quantity = guestItem.Quantity,

                                    AddedAt = DateTime.UtcNow,

                                    IsActive = true,

                                    IsDeleted = false
                                };

                            db.CustomerShoppingCartItems
                                .Add(targetItem);
                        }
                        else
                        {
                            targetItem.Quantity =
                                (int)totalQuantity;

                            targetItem.IsActive = true;

                            targetItem.IsDeleted = false;

                            targetItem.DeletedAt = null;

                            targetItem.LastQuantityUpdateAt =
                                DateTime.UtcNow;
                        }
                        merged.Add(targetItem);
                    }

                    // Keep guest cart and its original items
                    // for historical purposes.

                    guestCart.Status =
                        ShoppingCartStatus.Abandoned;

                    guestCart.AbandonedAt =
                        DateTime.UtcNow;

                    guestCart.LastActivityAt =
                        DateTime.UtcNow;

                    customerCart.LastActivityAt =
                        DateTime.UtcNow;

                    await db.SaveChangesAsync(ct);
                    if (merged.Count > 0)
                    {
                        var quote = await ReadSaleQuoteAsync(db, customerCart, ct);
                        foreach (var item in merged)
                            EnsureSaleQuantity(quote, item.Id);
                    }

                    return customerCart.Id;
                },
                cancellationToken);

            return await ReadSummaryAsync(
                cartId,
                cancellationToken);
        }
    }
}
