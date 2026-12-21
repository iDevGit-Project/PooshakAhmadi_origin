#nullable enable annotations
using Gbook.Domain.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PooshakAhmadi.Application.Pricing;
using PooshakAhmadi.Domain.Entities;
using PooshakAhmadi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Infrastructure.Pricing
{
    public sealed class SalesChannelPricingService
        : ISalesChannelPricingService
    {
        // ==========================================
        // Dependencies
        // ==========================================

        private readonly IServiceScopeFactory _scopeFactory;

        private readonly SalesChannelPricingOptions _options;

        private readonly SmartPricingOptions _smartOptions;


        // ==========================================
        // Constructor
        // ==========================================

        public SalesChannelPricingService(
            IServiceScopeFactory scopeFactory,
            SalesChannelPricingOptions options,
            SmartPricingOptions smartOptions)
        {
            _scopeFactory = scopeFactory;
            _options = options;
            _smartOptions = smartOptions;
        }


        // ==========================================
        // Financial Limits
        // ==========================================

        private const decimal MaxPrice =
            9999999999999999.99m;


        // ==========================================
        // Resolve Sales Channel Price
        // ==========================================

        public Task<SalesChannelPriceResult> GetPriceAsync(
            int productId,
            int productVariantId,
            SalesChannel channel,
            CancellationToken cancellationToken = default)
        {
            ValidateChannel(channel);

            if (productId <= 0 || productVariantId <= 0)
            {
                throw new ArgumentException(
                    "شناسه محصول یا تنوع کالا نامعتبر است.");
            }

            return RunAsync(
                async (db, engine, ct) =>
                {
                    // ==============================
                    // Evaluate Smart Pricing
                    // ==============================

                    var prices =
                        await engine.EvaluateInTransactionAsync(
                            db,
                            productId,
                            ct);


                    var globalPrice = prices
                        .SingleOrDefault(x =>
                            x.ProductVariantId == productVariantId &&
                            x.Scope == PriceScope.Global);


                    if (globalPrice == null)
                    {
                        throw new KeyNotFoundException(
                            "قیمت عمومی کالا یافت نشد.");
                    }


                    // ==============================
                    // Unified Pricing
                    // ==============================

                    if (!_options.AllowIndependentOnlinePrices)
                    {
                        return FromGlobal(
                            globalPrice,
                            channel);
                    }


                    // ==============================
                    // Load Channel-Specific Price
                    // ==============================

                    var channelPrice =
                        await db.SalesChannelPrices
                            .AsNoTracking()
                            .SingleOrDefaultAsync(
                                x =>
                                    x.ProductVariantId ==
                                        productVariantId &&
                                    x.Channel == channel &&
                                    x.IsActive &&
                                    !x.IsDeleted &&
                                    x.UseCustomPrice,
                                ct);


                    if (channelPrice == null)
                    {
                        return FromGlobal(
                            globalPrice,
                            channel);
                    }


                    // ==============================
                    // Resolve Channel Price
                    // ==============================

                    decimal listPrice =
                        channelPrice.Price;

                    decimal finalPrice =
                        channelPrice.EffectivePrice;


                    bool automaticApplied = false;


                    // ==============================
                    // Smart Discount Integration
                    // ==============================

                    if (globalPrice.AutomaticPrice.HasValue &&
                        globalPrice.AutomaticPrice.Value <= finalPrice)
                    {
                        finalPrice =
                            globalPrice.AutomaticPrice.Value;

                        automaticApplied = true;
                    }


                    // ==============================
                    // Financial Validation
                    // ==============================

                    bool validPrice =
                        listPrice > 0 &&
                        finalPrice > 0 &&
                        finalPrice <= listPrice;


                    bool validCost =
                        globalPrice.CostFloor.HasValue &&
                        globalPrice.CostFloor.Value >= 0;


                    bool belowCost =
                        validCost &&
                        finalPrice <
                            globalPrice.CostFloor!.Value;


                    bool belowCostAuthorized =
                        automaticApplied &&
                        globalPrice.AutomaticBelowCostApproved;


                    bool canSell =
                        globalPrice.CanSell &&
                        validPrice &&
                        validCost &&
                        (!belowCost || belowCostAuthorized);


                    string reason;

                    if (!globalPrice.CanSell)
                    {
                        reason = globalPrice.Reason;
                    }
                    else if (!validPrice)
                    {
                        reason =
                            "قیمت کانال فروش نامعتبر است.";
                    }
                    else if (!validCost)
                    {
                        reason =
                            "بهای خرید معتبر برای قیمت اختصاصی موجود نیست.";
                    }
                    else if (belowCost && !belowCostAuthorized)
                    {
                        reason =
                            "فروش زیر بهای خرید نیازمند مجوز معتبر است.";
                    }
                    else if (automaticApplied)
                    {
                        reason =
                            "قیمت کانال فروش با تخفیف هوشمند.";
                    }
                    else
                    {
                        reason =
                            "قیمت اختصاصی کانال فروش.";
                    }


                    return new SalesChannelPriceResult(
                        productVariantId,
                        channel,
                        listPrice,
                        finalPrice,
                        true,
                        automaticApplied,
                        canSell,
                        globalPrice.AvailableStock,
                        reason);

                },
                cancellationToken);
        }


        // ==========================================
        // Resolve From Global Pricing
        // ==========================================

        private static SalesChannelPriceResult FromGlobal(
            SmartPriceResult price,
            SalesChannel channel)
        {
            return new SalesChannelPriceResult(
                price.ProductVariantId,
                channel,
                price.ListPrice,
                price.FinalPrice,
                false,
                price.AutomaticPrice.HasValue,
                price.CanSell,
                price.AvailableStock,
                price.Reason);
        }


        // ==========================================
        // Update Channel Price
        // ==========================================

        public async Task UpdatePriceAsync(
            UpdateSalesChannelPriceRequest request,
            int actorUserId,
            CancellationToken cancellationToken = default)
        {
            ValidateRequest(request);

            await RunAsync(
                async (db, engine, ct) =>
                {
                    // ==============================
                    // Manager Authorization
                    // ==============================

                    string? actorName =
                        await RequireManagerAsync(
                            db,
                            actorUserId,
                            ct);


                    // ==============================
                    // Idempotency Key
                    // ==============================

                    string idempotencyKey =
                        "CHANNEL-" +
                        request.OperationId.ToString("N");


                    var previousOperation =
                        await db.ProductPriceHistories
                            .IgnoreQueryFilters()
                            .AsNoTracking()
                            .SingleOrDefaultAsync(
                                x => x.IdempotencyKey ==
                                    idempotencyKey,
                                ct);


                    if (previousOperation != null)
                    {
                        bool sameOperation =
                            previousOperation.PriceScope ==
                                PriceScope.SalesChannel &&

                            previousOperation.ProductVariantId ==
                                request.ProductVariantId &&

                            previousOperation.Channel ==
                                request.Channel &&

                            previousOperation.NewPrice ==
                                request.Price &&

                            previousOperation.NewDiscountedPrice ==
                                request.DiscountedPrice &&

                            previousOperation.NewUseCustomPrice ==
                                request.UseCustomPrice &&

                            previousOperation.ChangedByUserId ==
                                actorUserId &&

                            previousOperation.Reason ==
                                request.Reason;


                        if (!sameOperation)
                        {
                            throw new InvalidOperationException(
                                "شناسه عملیات قبلاً برای " +
                                "درخواست دیگری استفاده شده است.");
                        }

                        return true;
                    }


                    // ==============================
                    // Validate Product Variant
                    // ==============================

                    var variant =
                        await db.ProductVariants
                            .AsNoTracking()
                            .Include(x => x.Product)
                            .SingleOrDefaultAsync(
                                x =>
                                    x.Id ==
                                        request.ProductVariantId &&
                                    x.IsActive &&
                                    !x.IsDeleted,
                                ct);


                    if (variant == null ||
                        variant.Product == null ||
                        !variant.Product.IsActive ||
                        variant.Product.IsDeleted)
                    {
                        throw new InvalidOperationException(
                            "محصول یا تنوع کالا معتبر نیست.");
                    }


                    // ==============================
                    // Evaluate Existing Smart Pricing
                    // ==============================

                    var smartPrices =
                        await engine.EvaluateInTransactionAsync(
                            db,
                            variant.ProductId,
                            ct);


                    var globalPrice = smartPrices
                        .Single(x =>
                            x.ProductVariantId == variant.Id &&
                            x.Scope == PriceScope.Global);


                    // ==============================
                    // Below-Cost Validation
                    // ==============================

                    if (request.UseCustomPrice)
                    {
                        decimal effectivePrice =
                            request.DiscountedPrice ??
                            request.Price;


                        if (!globalPrice.CostFloor.HasValue ||
                            globalPrice.CostFloor.Value < 0)
                        {
                            throw new InvalidOperationException(
                                "برای ثبت قیمت اختصاصی فعال، " +
                                "بهای خرید معتبر الزامی است.");
                        }


                        if (effectivePrice <
                            globalPrice.CostFloor.Value)
                        {
                            throw new InvalidOperationException(
                                "ثبت دستی قیمت کانال فروش " +
                                "زیر بهای خرید مجاز نیست.");
                        }
                    }


                    // ==============================
                    // Load Current Channel Price
                    // ==============================

                    var entity =
                        await db.SalesChannelPrices
                            .IgnoreQueryFilters()
                            .SingleOrDefaultAsync(
                                x =>
                                    x.ProductVariantId ==
                                        request.ProductVariantId &&
                                    x.Channel ==
                                        request.Channel,
                                ct);


                    bool isNew = entity == null;


                    // ==============================
                    // Optimistic Concurrency
                    // ==============================

                    if (isNew)
                    {
                        if (request.ExpectedRowVersion != null)
                        {
                            throw new DbUpdateConcurrencyException(
                                "رکورد قیمت موردنظر وجود ندارد.");
                        }
                    }
                    else
                    {
                        if (request.ExpectedRowVersion == null ||
                            entity!.RowVersion == null ||
                            !entity.RowVersion.SequenceEqual(
                                request.ExpectedRowVersion))
                        {
                            throw new DbUpdateConcurrencyException(
                                "اطلاعات قیمت تغییر کرده است؛ " +
                                "مجدداً بارگذاری کنید.");
                        }
                    }


                    // ==============================
                    // Previous Price Snapshot
                    // ==============================

                    decimal? oldPrice =
                        entity?.Price;

                    decimal? oldDiscountedPrice =
                        entity?.DiscountedPrice;

                    bool? oldUseCustomPrice =
                        entity?.IsCustomPriceEnabled;


                    // ==============================
                    // Detect Price Change Type
                    // ==============================

                    PriceChangeType changeType =
                        PriceChangeType.SalesChannelPriceUpdated;


                    if (oldUseCustomPrice != true &&
                        request.UseCustomPrice)
                    {
                        changeType =
                            PriceChangeType.SalesChannelPriceEnabled;
                    }
                    else if (oldUseCustomPrice == true &&
                             !request.UseCustomPrice)
                    {
                        changeType =
                            PriceChangeType.SalesChannelPriceDisabled;
                    }


                    DateTime now = DateTime.UtcNow;


                    // ==============================
                    // Create Channel Price
                    // ==============================

                    if (entity == null)
                    {
                        entity = new SalesChannelPrice
                        {
                            ProductVariantId =
                                request.ProductVariantId,

                            Channel =
                                request.Channel
                        };


                        db.SalesChannelPrices.Add(entity);
                    }


                    // ==============================
                    // Update Channel Price
                    // ==============================

                    entity.Price =
                        request.Price;

                    entity.DiscountedPrice =
                        request.DiscountedPrice;

                    entity.UseCustomPrice =
                        request.UseCustomPrice;

                    entity.LastUpdatedByUserId =
                        actorUserId;

                    entity.LastPriceUpdateAt =
                        now;

                    entity.IsActive = true;

                    entity.IsDeleted = false;

                    entity.DeletedAt = null;


                    // ==============================
                    // Append-Only Price History
                    // ==============================

                    db.ProductPriceHistories.Add(
                        new ProductPriceHistory
                        {
                            ProductVariantId =
                                variant.Id,

                            PriceScope =
                                PriceScope.SalesChannel,

                            Channel =
                                request.Channel,

                            WarehouseInventoryId =
                                null,

                            ChangeType =
                                changeType,

                            OldPrice =
                                oldPrice,

                            NewPrice =
                                request.Price,

                            OldDiscountedPrice =
                                oldDiscountedPrice,

                            NewDiscountedPrice =
                                request.DiscountedPrice,

                            OldUseCustomPrice =
                                oldUseCustomPrice,

                            NewUseCustomPrice =
                                request.UseCustomPrice,

                            IdempotencyKey =
                                idempotencyKey,

                            OperationGroupId =
                                request.OperationId,

                            ChangedAt =
                                now,

                            ChangedByUserId =
                                actorUserId,

                            ChangedByUserName =
                                actorName,

                            ProductSKU =
                                variant.SKU,

                            ProductTitle =
                                variant.Product.Title,

                            Reason =
                                request.Reason
                        });


                    // ==============================
                    // Atomic Save
                    // ==============================

                    await db.SaveChangesAsync(ct);

                    return true;

                },
                cancellationToken);
        }


        // ==========================================
        // Channel Validation
        // ==========================================

        private static void ValidateChannel(
            SalesChannel channel)
        {
            if (!Enum.IsDefined(
                typeof(SalesChannel),
                channel))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(channel));
            }
        }


        // ==========================================
        // Request Validation
        // ==========================================

        private static void ValidateRequest(
            UpdateSalesChannelPriceRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            ValidateChannel(request.Channel);


            if (request.ProductVariantId <= 0)
            {
                throw new ArgumentException(
                    "شناسه تنوع کالا نامعتبر است.");
            }


            if (request.OperationId == Guid.Empty)
            {
                throw new ArgumentException(
                    "شناسه یکتای عملیات الزامی است.");
            }


            if (request.Price < 0 ||
                request.Price > MaxPrice ||
                decimal.Round(request.Price, 2) != request.Price)
            {
                throw new ArgumentException(
                    "قیمت فروش خارج از محدوده مجاز است.");
            }


            if (request.UseCustomPrice &&
                request.Price <= 0)
            {
                throw new ArgumentException(
                    "قیمت اختصاصی باید بیشتر از صفر باشد.");
            }


            if (request.DiscountedPrice.HasValue)
            {
                decimal discountedPrice =
                    request.DiscountedPrice.Value;


                if (discountedPrice <= 0 ||
                    discountedPrice > request.Price ||
                    decimal.Round(discountedPrice, 2) !=
                        discountedPrice)
                {
                    throw new ArgumentException(
                        "قیمت تخفیف‌خورده نامعتبر است.");
                }
            }


            if (request.Reason != null &&
                request.Reason.Length > 2000)
            {
                throw new ArgumentException(
                    "توضیحات تغییر قیمت بیش از حد مجاز است.");
            }
        }


        // ==========================================
        // Manager Authorization
        // ==========================================

        private async Task<string?> RequireManagerAsync(
            ApplicationDbContext db,
            int actorUserId,
            CancellationToken ct)
        {
            if (actorUserId <= 0)
            {
                throw new UnauthorizedAccessException(
                    "شناسه کاربر معتبر نیست.");
            }


            var managerRoles =
                (_smartOptions.ManagerRoles ??
                 Array.Empty<string>())
                .Where(x =>
                    !string.IsNullOrWhiteSpace(x))
                .Select(x =>
                    x.Trim().ToUpperInvariant())
                .Distinct()
                .ToArray();


            var authorizedUserIds =
                from userRole in db.UserRoles

                join role in db.Roles
                    on userRole.RoleId equals role.Id

                where userRole.UserId == actorUserId &&
                      managerRoles.Contains(
                          role.NormalizedName!)

                select userRole.UserId;


            var user =
                await db.Users
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        x =>
                            x.Id == actorUserId &&
                            authorizedUserIds.Contains(x.Id),
                        ct);


            if (user == null)
            {
                throw new UnauthorizedAccessException(
                    "مجوز مدیریت قیمت کانال فروش وجود ندارد.");
            }


            string? userName = user.UserName;


            if (userName != null &&
                userName.Length > 250)
            {
                userName =
                    userName.Substring(0, 250);
            }


            return userName;
        }


        // ==========================================
        // Execution Strategy & Transaction
        // ==========================================

        private async Task<T> RunAsync<T>(
            Func<
                ApplicationDbContext,
                InventoryBasedPricingEngine,
                CancellationToken,
                Task<T>> operation,

            CancellationToken ct)
        {
            await using var strategyScope =
                _scopeFactory.CreateAsyncScope();


            var strategyDb =
                strategyScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();


            var strategy =
                strategyDb.Database.CreateExecutionStrategy();


            return await strategy.ExecuteAsync(
                async () =>
                {
                    ct.ThrowIfCancellationRequested();


                    await using var scope =
                        _scopeFactory.CreateAsyncScope();


                    var db =
                        scope.ServiceProvider
                            .GetRequiredService<ApplicationDbContext>();


                    var engine =
                        scope.ServiceProvider
                            .GetRequiredService<
                                InventoryBasedPricingEngine>();


                    await using var transaction =
                        await db.Database.BeginTransactionAsync(
                            IsolationLevel.Serializable,
                            ct);


                    var result =
                        await operation(
                            db,
                            engine,
                            ct);


                    await transaction.CommitAsync(ct);


                    return result;
                });
        }
    }
}
