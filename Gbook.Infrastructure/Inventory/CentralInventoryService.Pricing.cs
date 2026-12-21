#nullable enable annotations
using Gbook.Domain.Context;
using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Application.Inventory.DTOs;
using PooshakAhmadi.Domain.Entities;
using PooshakAhmadi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Infrastructure.Inventory
{
    public sealed partial class CentralInventoryService
    {
        // ==========================================
        // Change Single Product Price
        // ==========================================

        public Task<PriceChangeResult> ChangePriceAsync(
            PriceChangeRequest request,
            int actorUserId,
            CancellationToken cancellationToken = default)
        {
            ValidatePriceChangeRequest(request);

            return RunInTransactionAsync<PriceChangeResult>(
                async (db, ct) =>
                {
                    string? actorName =
                        await RequireManagerAsync(
                            db,
                            actorUserId,
                            ct);

                    var result = await ChangePriceCoreAsync(
                        db,
                        request,
                        null,
                        actorUserId,
                        actorName,
                        ct);


                    // ==================================
                    // Smart Pricing Reevaluation
                    // ==================================

                    if (!result.IsDuplicateOperation)
                    {
                        await ReevaluateSmartPricingAsync(
                            db,
                            result.ProductVariantId,
                            ct);
                    }

                    return result;
                },
                cancellationToken);
        }


        // ==========================================
        // Bulk Price Changes
        // ==========================================

        public Task<IReadOnlyList<PriceChangeResult>>
            ExecuteBulkPriceChangeAsync(
                BulkPriceChangeRequest request,
                int actorUserId,
                CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (request.OperationGroupId == Guid.Empty)
            {
                throw new ArgumentException(
                    "شناسه گروه عملیات قیمت‌گذاری الزامی است.");
            }

            if (request.Items == null ||
                request.Items.Count == 0 ||
                request.Items.Count > MaxBulkItems)
            {
                throw new ArgumentException(
                    "تعداد اقلام عملیات گروهی نامعتبر است.");
            }

            var operationIds = new HashSet<Guid>();

            var targets = new HashSet<(int, int?)>();

            foreach (var item in request.Items)
            {
                ValidatePriceChangeRequest(item);

                if (!operationIds.Add(item.OperationId))
                {
                    throw new ArgumentException(
                        "شناسه عملیات قیمت‌گذاری تکراری است.");
                }

                if (!targets.Add(
                    (
                        item.ProductVariantId,
                        item.WarehouseInventoryId
                    )))
                {
                    throw new ArgumentException(
                        "هر محدوده قیمت فقط یک بار " +
                        "در عملیات گروهی قابل تغییر است.");
                }
            }

            return RunInTransactionAsync<
                IReadOnlyList<PriceChangeResult>>(
                async (db, ct) =>
                {
                    string? actorName =
                        await RequireManagerAsync(
                            db,
                            actorUserId,
                            ct);


                    // ==================================
                    // Validate Operation Group
                    // ==================================

                    var existingKeys =
                        await db.ProductPriceHistories
                            .IgnoreQueryFilters()
                            .AsNoTracking()
                            .Where(x =>
                                x.OperationGroupId ==
                                    request.OperationGroupId)
                            .Select(x => x.IdempotencyKey)
                            .ToListAsync(ct);

                    var requestedKeys = request.Items
                        .Select(x =>
                            BuildPriceOperationKey(
                                x.OperationId))
                        .ToHashSet(StringComparer.Ordinal);

                    if (existingKeys.Count > 0 &&
                        !requestedKeys.SetEquals(existingKeys))
                    {
                        throw new InvalidOperationException(
                            "شناسه گروه قیمت‌گذاری قبلاً " +
                            "برای عملیات دیگری استفاده شده است.");
                    }


                    // ==================================
                    // Execute Bulk Operations
                    // ==================================

                    var results =
                        new List<PriceChangeResult>();

                    foreach (var item in request.Items
                        .OrderBy(x => x.ProductVariantId)
                        .ThenBy(x => x.WarehouseInventoryId))
                    {
                        ct.ThrowIfCancellationRequested();

                        results.Add(
                            await ChangePriceCoreAsync(
                                db,
                                item,
                                request.OperationGroupId,
                                actorUserId,
                                actorName,
                                ct));
                    }


                    // ==================================
                    // Reevaluate Smart Pricing
                    // ==================================

                    await ReevaluateSmartPricingAsync(
                        db,
                        results
                            .Where(x => !x.IsDuplicateOperation)
                            .Select(x => x.ProductVariantId),
                        ct);


                    return results;
                },
                cancellationToken);
        }


        // ==========================================
        // Core Pricing Operation
        // ==========================================

        private async Task<PriceChangeResult>
            ChangePriceCoreAsync(
                ApplicationDbContext db,
                PriceChangeRequest request,
                Guid? operationGroupId,
                int actorUserId,
                string? actorName,
                CancellationToken ct)
        {
            // ======================================
            // Idempotency
            // ======================================

            string key =
                BuildPriceOperationKey(
                    request.OperationId);

            string operationFingerprint =
                "REQ-SHA256:" + Fingerprint(new
                {
                    request,
                    operationGroupId,
                    actorUserId
                });

            var previousOperation =
                await db.ProductPriceHistories
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        x => x.IdempotencyKey == key,
                        ct);

            if (previousOperation != null)
            {
                if (previousOperation.InternalNotes !=
                        operationFingerprint ||
                    previousOperation.ChangedByUserId !=
                        actorUserId ||
                    previousOperation.OperationGroupId !=
                        operationGroupId)
                {
                    throw new InvalidOperationException(
                        "شناسه عملیات قبلاً برای " +
                        "درخواست دیگری استفاده شده است.");
                }

                return MapPriceChange(
                    previousOperation,
                    request.OperationId,
                    true,
                    null);
            }


            // ======================================
            // Load Product Variant
            // ======================================

            var variant =
                await db.ProductVariants
                    .Include(x => x.Product)
                    .SingleOrDefaultAsync(
                        x =>
                            x.Id == request.ProductVariantId &&
                            x.IsActive &&
                            !x.IsDeleted,
                        ct);

            if (variant == null ||
                variant.Product == null ||
                // Inactive products can be prepared by authorized managers.
                // Sales/reservations continue enforcing active product separately.
                variant.Product.IsDeleted)
            {
                throw new InvalidOperationException(
                    "محصول یا تنوع کالا معتبر نیست.");
            }


            // ======================================
            // Price Variables
            // ======================================

            WarehouseInventory? inventory = null;

            WarehouseProductPrice? warehousePrice = null;

            decimal? oldPrice;

            decimal? oldDiscountedPrice;

            bool? oldUseCustomPrice = null;

            bool? newUseCustomPrice = null;


            // ======================================
            // Global Pricing
            // ======================================

            if (request.PriceScope == PriceScope.Global)
            {
                CheckRowVersion(
                    variant.RowVersion,
                    request.ExpectedRowVersion!);

                oldPrice = variant.Price;

                oldDiscountedPrice =
                    variant.DiscountedPrice;
            }


            // ======================================
            // Warehouse Pricing
            // ======================================

            else
            {
                inventory =
                    await LoadReservationInventoryAsync(
                        db,
                        request.WarehouseInventoryId!.Value,
                        ct);

                ValidateInventory(inventory);

                if (inventory.ProductVariantId != variant.Id)
                {
                    throw new InvalidOperationException(
                        "موجودی انبار متعلق به این کالا نیست.");
                }

                warehousePrice =
                    await db.WarehouseProductPrices
                        .IgnoreQueryFilters()
                        .SingleOrDefaultAsync(
                            x =>
                                x.WarehouseInventoryId ==
                                    inventory.Id,
                            ct);

                if (warehousePrice != null)
                {
                    if (request.ExpectedRowVersion == null)
                    {
                        throw new DbUpdateConcurrencyException(
                            "نسخه معتبر رکورد قیمت الزامی است.");
                    }

                    CheckRowVersion(
                        warehousePrice.RowVersion,
                        request.ExpectedRowVersion);
                }
                else if (request.ExpectedRowVersion != null)
                {
                    throw new DbUpdateConcurrencyException(
                        "رکورد قیمت اختصاصی یافت نشد.");
                }

                oldPrice = warehousePrice?.Price;

                oldDiscountedPrice =
                    warehousePrice?.DiscountedPrice;

                oldUseCustomPrice =
                    warehousePrice?.IsCustomPriceEnabled;

                newUseCustomPrice = true;
            }


            // ======================================
            // Calculate New Price
            // ======================================

            decimal newPrice;

            decimal? newDiscountedPrice;

            if (request.ChangeType ==
                PriceChangeType.RevertToGlobalPrice)
            {
                if (warehousePrice == null ||
                    !warehousePrice.IsCustomPriceEnabled)
                {
                    throw new InvalidOperationException(
                        "قیمت اختصاصی فعالی برای غیرفعال‌سازی وجود ندارد.");
                }

                // Preserve existing warehouse prices

                newPrice = warehousePrice.Price;

                newDiscountedPrice =
                    warehousePrice.DiscountedPrice;

                newUseCustomPrice = false;
            }
            else
            {
                if (request.PriceScope ==
                        PriceScope.Warehouse &&
                    !IsDirectPriceChange(request.ChangeType) &&
                    oldUseCustomPrice != true)
                {
                    throw new InvalidOperationException(
                        "ابتدا قیمت اختصاصی انبار را تعریف کنید.");
                }

                var calculated = CalculateNewPrices(
                    request,
                    oldPrice,
                    oldDiscountedPrice);

                newPrice = calculated.Price;

                newDiscountedPrice =
                    calculated.DiscountedPrice;
            }


            // ======================================
            // Validate Financial Values
            // ======================================

            ValidatePricePair(
                newPrice,
                newDiscountedPrice);


            // ======================================
            // Below-Cost Protection
            // ======================================

            decimal effectivePrice =
                newDiscountedPrice ?? newPrice;

            if (newUseCustomPrice == false)
            {
                effectivePrice =
                    variant.DiscountedPrice ??
                    variant.Price;
            }

            await ValidateManualPriceAgainstCostAsync(
                db,
                variant.Id,
                inventory,
                effectivePrice,
                ct);


            // ======================================
            // Reject No-Change Operations
            // ======================================

            if (oldPrice == newPrice &&
                oldDiscountedPrice == newDiscountedPrice &&
                oldUseCustomPrice == newUseCustomPrice &&
                (warehousePrice == null ||
                 (warehousePrice.IsActive &&
                  !warehousePrice.IsDeleted)))
            {
                throw new InvalidOperationException(
                    "درخواست هیچ تغییری در قیمت ایجاد نمی‌کند.");
            }


            DateTime now = DateTime.UtcNow;


            // ======================================
            // Update Global Price
            // ======================================

            if (request.PriceScope == PriceScope.Global)
            {
                variant.Price = newPrice;

                variant.DiscountedPrice =
                    newDiscountedPrice;
            }


            // ======================================
            // Update Warehouse Price
            // ======================================

            else
            {
                if (warehousePrice == null)
                {
                    warehousePrice =
                        new WarehouseProductPrice
                        {
                            WarehouseInventoryId =
                                inventory!.Id
                        };

                    db.WarehouseProductPrices
                        .Add(warehousePrice);
                }

                warehousePrice.Price = newPrice;

                warehousePrice.DiscountedPrice =
                    newDiscountedPrice;

                warehousePrice.UseCustomPrice =
                    newUseCustomPrice == true;

                warehousePrice.LastUpdatedByUserId =
                    actorUserId;

                warehousePrice.LastPriceUpdateAt =
                    now;

                warehousePrice.IsActive = true;

                warehousePrice.IsDeleted = false;

                warehousePrice.DeletedAt = null;
            }


            // ======================================
            // Append-Only Price History
            // ======================================

            var history = new ProductPriceHistory
            {
                ProductVariantId = variant.Id,

                WarehouseInventoryId = inventory?.Id,

                PriceScope = request.PriceScope,

                Channel = null,

                ChangeType = request.ChangeType,

                IdempotencyKey = key,

                OperationGroupId = operationGroupId,

                OldPrice = oldPrice,

                NewPrice = newPrice,

                OldDiscountedPrice =
                    oldDiscountedPrice,

                NewDiscountedPrice =
                    newDiscountedPrice,

                OldUseCustomPrice =
                    oldUseCustomPrice,

                NewUseCustomPrice =
                    newUseCustomPrice,

                AppliedPercentage =
                    IsPercentageChange(request.ChangeType)
                        ? request.Value
                        : null,

                AppliedAmount =
                    IsFixedAmountChange(request.ChangeType)
                        ? request.Value
                        : null,

                ChangedAt = now,

                ChangedByUserId = actorUserId,

                ChangedByUserName = actorName,

                ProductSKU = variant.SKU,

                ProductTitle = variant.Product.Title,

                WarehouseCode = inventory?.Warehouse.Code,

                WarehouseTitle = inventory?.Warehouse.Title,

                Reason = request.Reason,

                InternalNotes = operationFingerprint,

                IsActive = true,

                IsDeleted = false
            };

            db.ProductPriceHistories.Add(history);


            // ======================================
            // Atomic Save
            // ======================================

            await db.SaveChangesAsync(ct);

            byte[]? rowVersion =
                request.PriceScope == PriceScope.Global
                    ? variant.RowVersion
                    : warehousePrice?.RowVersion;

            return MapPriceChange(
                history,
                request.OperationId,
                false,
                rowVersion);
        }


        // ==========================================
        // Calculate New Price Values
        // ==========================================

        private static (
            decimal Price,
            decimal? DiscountedPrice)
            CalculateNewPrices(
                PriceChangeRequest request,
                decimal? oldPrice,
                decimal? oldDiscountedPrice)
        {
            // Direct Price Operations

            if (IsDirectPriceChange(request.ChangeType))
            {
                if (request.ChangeType ==
                        PriceChangeType.InitialPrice &&
                    oldPrice.HasValue &&
                    oldPrice.Value > 0)
                {
                    throw new InvalidOperationException(
                        "قیمت اولیه کالا قبلاً ثبت شده است.");
                }

                return (
                    request.Price!.Value,
                    request.DiscountedPrice
                );
            }

            if (!oldPrice.HasValue ||
                oldPrice.Value <= 0)
            {
                throw new InvalidOperationException(
                    "ابتدا قیمت پایه کالا را تعیین کنید.");
            }

            decimal currentPrice = oldPrice.Value;

            decimal? currentDiscount =
                oldDiscountedPrice;

            decimal value = request.Value ?? 0m;


            switch (request.ChangeType)
            {
                // Percentage Increase

                case PriceChangeType.PercentageIncrease:

                    currentPrice *=
                        1m + value / 100m;

                    currentDiscount *=
                        1m + value / 100m;

                    break;


                // Percentage Decrease

                case PriceChangeType.PercentageDecrease:

                    currentPrice *=
                        1m - value / 100m;

                    currentDiscount *=
                        1m - value / 100m;

                    break;


                // Fixed Amount Increase

                case PriceChangeType.FixedAmountIncrease:

                    currentPrice += value;

                    currentDiscount += value;

                    break;


                // Fixed Amount Decrease

                case PriceChangeType.FixedAmountDecrease:

                    currentPrice -= value;

                    currentDiscount -= value;

                    break;


                // Apply Manual Discount

                case PriceChangeType.DiscountApplied:

                    currentDiscount = value;

                    break;


                // Remove Manual Discount

                case PriceChangeType.DiscountRemoved:

                    currentDiscount = null;

                    break;


                default:

                    throw new InvalidOperationException(
                        "نوع عملیات قیمت‌گذاری نامعتبر است.");
            }

            return
            (
                RoundMoney(currentPrice),

                currentDiscount.HasValue
                    ? RoundMoney(currentDiscount.Value)
                    : null
            );
        }


        // ==========================================
        // Below-Cost Protection
        // ==========================================

        private static async Task
            ValidateManualPriceAgainstCostAsync(
                ApplicationDbContext db,
                int productVariantId,
                WarehouseInventory? inventory,
                decimal effectivePrice,
                CancellationToken ct)
        {
            // No sale is possible at a zero price.

            if (effectivePrice == 0)
                return;

            if (effectivePrice < 0)
            {
                throw new InvalidOperationException(
                    "قیمت مؤثر کالا نامعتبر است.");
            }

            var query = db.WarehouseInventories
                .AsNoTracking()
                .Where(x =>
                    x.ProductVariantId == productVariantId &&
                    x.IsActive &&
                    !x.IsDeleted &&
                    x.Warehouse.IsActive &&
                    !x.Warehouse.IsDeleted &&
                    x.Stock > 0);

            if (inventory != null)
            {
                query = query.Where(
                    x => x.Id == inventory.Id);
            }

            var costs = await query
                .Select(x => x.AverageCostPrice)
                .ToListAsync(ct);


            // Allow initial pricing before stocking.

            if (costs.Count == 0)
                return;


            // Unknown cost must not be treated as zero.

            if (costs.Any(x =>
                !x.HasValue || x.Value < 0))
            {
                throw new InvalidOperationException(
                    "بهای خرید معتبر برای تمام موجودی‌های " +
                    "مشمول قیمت‌گذاری ثبت نشده است.");
            }

            decimal costFloor =
                costs.Max(x => x!.Value);

            if (effectivePrice < costFloor)
            {
                throw new InvalidOperationException(
                    "ثبت دستی قیمت زیر بهای خرید مجاز نیست.");
            }
        }


        // ==========================================
        // Validate Price Change Request
        // ==========================================

        private static void ValidatePriceChangeRequest(
            PriceChangeRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (request.ProductVariantId <= 0 ||
                request.OperationId == Guid.Empty)
            {
                throw new ArgumentException(
                    "اطلاعات عملیات قیمت‌گذاری نامعتبر است.");
            }


            // ======================================
            // Validate Price Scope
            // ======================================

            if (request.PriceScope == PriceScope.Global)
            {
                if (request.WarehouseInventoryId.HasValue)
                {
                    throw new ArgumentException(
                        "قیمت عمومی نباید شناسه انبار داشته باشد.");
                }

                if (request.ExpectedRowVersion == null ||
                    request.ExpectedRowVersion.Length != 8)
                {
                    throw new ArgumentException(
                        "نسخه معتبر رکورد کالا الزامی است.");
                }
            }
            else if (request.PriceScope ==
                     PriceScope.Warehouse)
            {
                if (!request.WarehouseInventoryId.HasValue ||
                    request.WarehouseInventoryId.Value <= 0)
                {
                    throw new ArgumentException(
                        "شناسه موجودی انبار الزامی است.");
                }

                if (request.ExpectedRowVersion != null &&
                    request.ExpectedRowVersion.Length != 8)
                {
                    throw new ArgumentException(
                        "نسخه رکورد قیمت نامعتبر است.");
                }
            }
            else
            {
                throw new ArgumentException(
                    "محدوده قیمت‌گذاری نامعتبر است.");
            }


            // ======================================
            // Validate Direct Price Changes
            // ======================================

            if (IsDirectPriceChange(request.ChangeType))
            {
                if (!request.Price.HasValue ||
                    request.Value.HasValue)
                {
                    throw new ArgumentException(
                        "اطلاعات تعیین مستقیم قیمت نامعتبر است.");
                }

                ValidatePricePair(
                    request.Price.Value,
                    request.DiscountedPrice);
            }
            else
            {
                if (request.Price.HasValue ||
                    request.DiscountedPrice.HasValue)
                {
                    throw new ArgumentException(
                        "قیمت مستقیم نباید هم‌زمان " +
                        "با عملیات محاسباتی ارسال شود.");
                }

                switch (request.ChangeType)
                {
                    case PriceChangeType.PercentageIncrease:

                        ValidateChangeValue(
                            request.Value,
                            1000m);

                        break;


                    case PriceChangeType.PercentageDecrease:

                        ValidateChangeValue(
                            request.Value,
                            99.99m);

                        break;


                    case PriceChangeType.FixedAmountIncrease:
                    case PriceChangeType.FixedAmountDecrease:
                    case PriceChangeType.DiscountApplied:

                        ValidateChangeValue(
                            request.Value,
                            MaxMoney);

                        break;


                    case PriceChangeType.DiscountRemoved:

                        if (request.Value.HasValue)
                        {
                            throw new ArgumentException(
                                "حذف تخفیف به مقدار عددی نیاز ندارد.");
                        }

                        break;


                    case PriceChangeType.RevertToGlobalPrice:

                        if (request.PriceScope !=
                                PriceScope.Warehouse ||
                            request.Value.HasValue)
                        {
                            throw new ArgumentException(
                                "عملیات بازگشت به قیمت عمومی نامعتبر است.");
                        }

                        break;


                    default:

                        throw new ArgumentException(
                            "نوع تغییر قیمت مجاز نیست.");
                }
            }

            ValidateLength(
                request.Reason,
                2000,
                nameof(request.Reason));
        }


        // ==========================================
        // Validate Price Pair
        // ==========================================

        private static void ValidatePricePair(
            decimal price,
            decimal? discountedPrice)
        {
            if (price <= 0 ||
                price > MaxMoney ||
                decimal.Round(price, 2) != price)
            {
                throw new ArgumentException(
                    "قیمت پایه کالا نامعتبر است.");
            }

            if (discountedPrice.HasValue)
            {
                if (discountedPrice.Value <= 0 ||
                    discountedPrice.Value > price ||
                    decimal.Round(discountedPrice.Value, 2) !=
                        discountedPrice.Value)
                {
                    throw new ArgumentException(
                        "قیمت تخفیف‌خورده کالا نامعتبر است.");
                }
            }
        }


        // ==========================================
        // Validate Numeric Change Value
        // ==========================================

        private static void ValidateChangeValue(
            decimal? value,
            decimal maximum)
        {
            if (!value.HasValue ||
                value.Value <= 0 ||
                value.Value > maximum ||
                decimal.Round(value.Value, 2) != value.Value)
            {
                throw new ArgumentException(
                    "مقدار تغییر قیمت خارج از محدوده مجاز است.");
            }
        }


        // ==========================================
        // Price Change Classification
        // ==========================================

        private static bool IsDirectPriceChange(
            PriceChangeType type)
        {
            return type == PriceChangeType.InitialPrice ||
                   type == PriceChangeType.ManualUpdate ||
                   type == PriceChangeType.FixedPrice ||
                   type == PriceChangeType.Correction;
        }

        private static bool IsPercentageChange(
            PriceChangeType type)
        {
            return type ==
                       PriceChangeType.PercentageIncrease ||
                   type ==
                       PriceChangeType.PercentageDecrease;
        }

        private static bool IsFixedAmountChange(
            PriceChangeType type)
        {
            return type ==
                       PriceChangeType.FixedAmountIncrease ||
                   type ==
                       PriceChangeType.FixedAmountDecrease;
        }


        // ==========================================
        // Financial Rounding
        // ==========================================

        private static decimal RoundMoney(decimal value)
        {
            return decimal.Round(
                value,
                2,
                MidpointRounding.AwayFromZero);
        }


        // ==========================================
        // Stable Price Operation Key
        // ==========================================

        private static string BuildPriceOperationKey(
            Guid operationId)
        {
            return "PRICE-" + operationId.ToString("N");
        }


        // ==========================================
        // Map Price Change Result
        // ==========================================

        private static PriceChangeResult MapPriceChange(
            ProductPriceHistory history,
            Guid operationId,
            bool isDuplicate,
            byte[]? rowVersion)
        {
            return new PriceChangeResult
            {
                OperationId = operationId,

                OperationGroupId =
                    history.OperationGroupId,

                PriceHistoryId = history.Id,

                ProductVariantId =
                    history.ProductVariantId,

                WarehouseInventoryId =
                    history.WarehouseInventoryId,

                SKU = history.ProductSKU,

                ProductTitle = history.ProductTitle,

                PriceScope = history.PriceScope,

                ChangeType = history.ChangeType,

                OldPrice = history.OldPrice,

                OldDiscountedPrice =
                    history.OldDiscountedPrice,

                NewPrice = history.NewPrice,

                NewDiscountedPrice =
                    history.NewDiscountedPrice,

                OldUseCustomPrice =
                    history.OldUseCustomPrice,

                NewUseCustomPrice =
                    history.NewUseCustomPrice,

                ChangedAt = history.ChangedAt,

                IsDuplicateOperation = isDuplicate,

                RowVersion = isDuplicate
                    ? null
                    : rowVersion?.ToArray()
            };
        }
    }

    //public sealed partial class CentralInventoryService
    //{
    //    // ==========================================
    //    // Change Single Product Price
    //    // ==========================================

    //    public Task<PriceChangeResult> ChangePriceAsync(
    //        PriceChangeRequest request,
    //        int actorUserId,
    //        CancellationToken cancellationToken = default)
    //    {
    //        ValidatePriceChangeRequest(request);

    //        return RunInTransactionAsync<PriceChangeResult>(
    //            async (db, ct) =>
    //            {
    //                string? actorName =
    //                    await RequireManagerAsync(
    //                        db,
    //                        actorUserId,
    //                        ct);

    //                var result = await ChangePriceCoreAsync(
    //                    db,
    //                    request,
    //                    null,
    //                    actorUserId,
    //                    actorName,
    //                    ct);


    //                // ==================================
    //                // Smart Pricing Reevaluation
    //                // ==================================

    //                if (!result.IsDuplicateOperation)
    //                {
    //                    await ReevaluateSmartPricingAsync(
    //                        db,
    //                        result.ProductVariantId,
    //                        ct);
    //                }

    //                return result;
    //            },
    //            cancellationToken);
    //    }


    //    // ==========================================
    //    // Bulk Price Changes
    //    // ==========================================

    //    public Task<IReadOnlyList<PriceChangeResult>>
    //        ExecuteBulkPriceChangeAsync(
    //            BulkPriceChangeRequest request,
    //            int actorUserId,
    //            CancellationToken cancellationToken = default)
    //    {
    //        ArgumentNullException.ThrowIfNull(request);

    //        if (request.OperationGroupId == Guid.Empty)
    //        {
    //            throw new ArgumentException(
    //                "شناسه گروه عملیات قیمت‌گذاری الزامی است.");
    //        }

    //        if (request.Items == null ||
    //            request.Items.Count == 0 ||
    //            request.Items.Count > MaxBulkItems)
    //        {
    //            throw new ArgumentException(
    //                "تعداد اقلام عملیات گروهی نامعتبر است.");
    //        }

    //        var operationIds = new HashSet<Guid>();

    //        var targets = new HashSet<(int, int?)>();

    //        foreach (var item in request.Items)
    //        {
    //            ValidatePriceChangeRequest(item);

    //            if (!operationIds.Add(item.OperationId))
    //            {
    //                throw new ArgumentException(
    //                    "شناسه عملیات قیمت‌گذاری تکراری است.");
    //            }

    //            if (!targets.Add(
    //                (
    //                    item.ProductVariantId,
    //                    item.WarehouseInventoryId
    //                )))
    //            {
    //                throw new ArgumentException(
    //                    "هر محدوده قیمت فقط یک بار " +
    //                    "در عملیات گروهی قابل تغییر است.");
    //            }
    //        }

    //        return RunInTransactionAsync<
    //            IReadOnlyList<PriceChangeResult>>(
    //            async (db, ct) =>
    //            {
    //                string? actorName =
    //                    await RequireManagerAsync(
    //                        db,
    //                        actorUserId,
    //                        ct);


    //                // ==================================
    //                // Validate Operation Group
    //                // ==================================

    //                var existingKeys =
    //                    await db.ProductPriceHistories
    //                        .IgnoreQueryFilters()
    //                        .AsNoTracking()
    //                        .Where(x =>
    //                            x.OperationGroupId ==
    //                                request.OperationGroupId)
    //                        .Select(x => x.IdempotencyKey)
    //                        .ToListAsync(ct);

    //                var requestedKeys = request.Items
    //                    .Select(x =>
    //                        BuildPriceOperationKey(
    //                            x.OperationId))
    //                    .ToHashSet(StringComparer.Ordinal);

    //                if (existingKeys.Count > 0 &&
    //                    !requestedKeys.SetEquals(existingKeys))
    //                {
    //                    throw new InvalidOperationException(
    //                        "شناسه گروه قیمت‌گذاری قبلاً " +
    //                        "برای عملیات دیگری استفاده شده است.");
    //                }


    //                // ==================================
    //                // Execute Bulk Operations
    //                // ==================================

    //                var results =
    //                    new List<PriceChangeResult>();

    //                foreach (var item in request.Items
    //                    .OrderBy(x => x.ProductVariantId)
    //                    .ThenBy(x => x.WarehouseInventoryId))
    //                {
    //                    ct.ThrowIfCancellationRequested();

    //                    results.Add(
    //                        await ChangePriceCoreAsync(
    //                            db,
    //                            item,
    //                            request.OperationGroupId,
    //                            actorUserId,
    //                            actorName,
    //                            ct));
    //                }


    //                // ==================================
    //                // Reevaluate Smart Pricing
    //                // ==================================

    //                await ReevaluateSmartPricingAsync(
    //                    db,
    //                    results
    //                        .Where(x => !x.IsDuplicateOperation)
    //                        .Select(x => x.ProductVariantId),
    //                    ct);


    //                return results;
    //            },
    //            cancellationToken);
    //    }


    //    // ==========================================
    //    // Core Pricing Operation
    //    // ==========================================

    //    private async Task<PriceChangeResult>
    //        ChangePriceCoreAsync(
    //            ApplicationDbContext db,
    //            PriceChangeRequest request,
    //            Guid? operationGroupId,
    //            int actorUserId,
    //            string? actorName,
    //            CancellationToken ct)
    //    {
    //        // ======================================
    //        // Idempotency
    //        // ======================================

    //        string key =
    //            BuildPriceOperationKey(
    //                request.OperationId);

    //        string operationFingerprint =
    //            "REQ-SHA256:" + Fingerprint(new
    //            {
    //                request,
    //                operationGroupId,
    //                actorUserId
    //            });

    //        var previousOperation =
    //            await db.ProductPriceHistories
    //                .IgnoreQueryFilters()
    //                .AsNoTracking()
    //                .SingleOrDefaultAsync(
    //                    x => x.IdempotencyKey == key,
    //                    ct);

    //        if (previousOperation != null)
    //        {
    //            if (previousOperation.InternalNotes !=
    //                    operationFingerprint ||
    //                previousOperation.ChangedByUserId !=
    //                    actorUserId ||
    //                previousOperation.OperationGroupId !=
    //                    operationGroupId)
    //            {
    //                throw new InvalidOperationException(
    //                    "شناسه عملیات قبلاً برای " +
    //                    "درخواست دیگری استفاده شده است.");
    //            }

    //            return MapPriceChange(
    //                previousOperation,
    //                request.OperationId,
    //                true,
    //                null);
    //        }


    //        // ======================================
    //        // Load Product Variant
    //        // ======================================

    //        var variant =
    //            await db.ProductVariants
    //                .Include(x => x.Product)
    //                .SingleOrDefaultAsync(
    //                    x =>
    //                        x.Id == request.ProductVariantId &&
    //                        x.IsActive &&
    //                        !x.IsDeleted,
    //                    ct);

    //        if (variant == null ||
    //            variant.Product == null ||
    //            !variant.Product.IsActive ||
    //            variant.Product.IsDeleted)
    //        {
    //            throw new InvalidOperationException(
    //                "محصول یا تنوع کالا معتبر نیست.");
    //        }


    //        // ======================================
    //        // Price Variables
    //        // ======================================

    //        WarehouseInventory? inventory = null;

    //        WarehouseProductPrice? warehousePrice = null;

    //        decimal? oldPrice;

    //        decimal? oldDiscountedPrice;

    //        bool? oldUseCustomPrice = null;

    //        bool? newUseCustomPrice = null;


    //        // ======================================
    //        // Global Pricing
    //        // ======================================

    //        if (request.PriceScope == PriceScope.Global)
    //        {
    //            CheckRowVersion(
    //                variant.RowVersion,
    //                request.ExpectedRowVersion!);

    //            oldPrice = variant.Price;

    //            oldDiscountedPrice =
    //                variant.DiscountedPrice;
    //        }


    //        // ======================================
    //        // Warehouse Pricing
    //        // ======================================

    //        else
    //        {
    //            inventory =
    //                await LoadReservationInventoryAsync(
    //                    db,
    //                    request.WarehouseInventoryId!.Value,
    //                    ct);

    //            ValidateInventory(inventory);

    //            if (inventory.ProductVariantId != variant.Id)
    //            {
    //                throw new InvalidOperationException(
    //                    "موجودی انبار متعلق به این کالا نیست.");
    //            }

    //            warehousePrice =
    //                await db.WarehouseProductPrices
    //                    .IgnoreQueryFilters()
    //                    .SingleOrDefaultAsync(
    //                        x =>
    //                            x.WarehouseInventoryId ==
    //                                inventory.Id,
    //                        ct);

    //            if (warehousePrice != null)
    //            {
    //                if (request.ExpectedRowVersion == null)
    //                {
    //                    throw new DbUpdateConcurrencyException(
    //                        "نسخه معتبر رکورد قیمت الزامی است.");
    //                }

    //                CheckRowVersion(
    //                    warehousePrice.RowVersion,
    //                    request.ExpectedRowVersion);
    //            }
    //            else if (request.ExpectedRowVersion != null)
    //            {
    //                throw new DbUpdateConcurrencyException(
    //                    "رکورد قیمت اختصاصی یافت نشد.");
    //            }

    //            oldPrice = warehousePrice?.Price;

    //            oldDiscountedPrice =
    //                warehousePrice?.DiscountedPrice;

    //            oldUseCustomPrice =
    //                warehousePrice?.IsCustomPriceEnabled;

    //            newUseCustomPrice = true;
    //        }


    //        // ======================================
    //        // Calculate New Price
    //        // ======================================

    //        decimal newPrice;

    //        decimal? newDiscountedPrice;

    //        if (request.ChangeType ==
    //            PriceChangeType.RevertToGlobalPrice)
    //        {
    //            if (warehousePrice == null ||
    //                !warehousePrice.IsCustomPriceEnabled)
    //            {
    //                throw new InvalidOperationException(
    //                    "قیمت اختصاصی فعالی برای غیرفعال‌سازی وجود ندارد.");
    //            }

    //            // Preserve existing warehouse prices

    //            newPrice = warehousePrice.Price;

    //            newDiscountedPrice =
    //                warehousePrice.DiscountedPrice;

    //            newUseCustomPrice = false;
    //        }
    //        else
    //        {
    //            if (request.PriceScope ==
    //                    PriceScope.Warehouse &&
    //                !IsDirectPriceChange(request.ChangeType) &&
    //                oldUseCustomPrice != true)
    //            {
    //                throw new InvalidOperationException(
    //                    "ابتدا قیمت اختصاصی انبار را تعریف کنید.");
    //            }

    //            var calculated = CalculateNewPrices(
    //                request,
    //                oldPrice,
    //                oldDiscountedPrice);

    //            newPrice = calculated.Price;

    //            newDiscountedPrice =
    //                calculated.DiscountedPrice;
    //        }


    //        // ======================================
    //        // Validate Financial Values
    //        // ======================================

    //        ValidatePricePair(
    //            newPrice,
    //            newDiscountedPrice);


    //        // ======================================
    //        // Below-Cost Protection
    //        // ======================================

    //        decimal effectivePrice =
    //            newDiscountedPrice ?? newPrice;

    //        if (newUseCustomPrice == false)
    //        {
    //            effectivePrice =
    //                variant.DiscountedPrice ??
    //                variant.Price;
    //        }

    //        await ValidateManualPriceAgainstCostAsync(
    //            db,
    //            variant.Id,
    //            inventory,
    //            effectivePrice,
    //            ct);


    //        // ======================================
    //        // Reject No-Change Operations
    //        // ======================================

    //        if (oldPrice == newPrice &&
    //            oldDiscountedPrice == newDiscountedPrice &&
    //            oldUseCustomPrice == newUseCustomPrice &&
    //            (warehousePrice == null ||
    //             (warehousePrice.IsActive &&
    //              !warehousePrice.IsDeleted)))
    //        {
    //            throw new InvalidOperationException(
    //                "درخواست هیچ تغییری در قیمت ایجاد نمی‌کند.");
    //        }


    //        DateTime now = DateTime.UtcNow;


    //        // ======================================
    //        // Update Global Price
    //        // ======================================

    //        if (request.PriceScope == PriceScope.Global)
    //        {
    //            variant.Price = newPrice;

    //            variant.DiscountedPrice =
    //                newDiscountedPrice;
    //        }


    //        // ======================================
    //        // Update Warehouse Price
    //        // ======================================

    //        else
    //        {
    //            if (warehousePrice == null)
    //            {
    //                warehousePrice =
    //                    new WarehouseProductPrice
    //                    {
    //                        WarehouseInventoryId =
    //                            inventory!.Id
    //                    };

    //                db.WarehouseProductPrices
    //                    .Add(warehousePrice);
    //            }

    //            warehousePrice.Price = newPrice;

    //            warehousePrice.DiscountedPrice =
    //                newDiscountedPrice;

    //            warehousePrice.UseCustomPrice =
    //                newUseCustomPrice == true;

    //            warehousePrice.LastUpdatedByUserId =
    //                actorUserId;

    //            warehousePrice.LastPriceUpdateAt =
    //                now;

    //            warehousePrice.IsActive = true;

    //            warehousePrice.IsDeleted = false;

    //            warehousePrice.DeletedAt = null;
    //        }


    //        // ======================================
    //        // Append-Only Price History
    //        // ======================================

    //        var history = new ProductPriceHistory
    //        {
    //            ProductVariantId = variant.Id,

    //            WarehouseInventoryId = inventory?.Id,

    //            PriceScope = request.PriceScope,

    //            Channel = null,

    //            ChangeType = request.ChangeType,

    //            IdempotencyKey = key,

    //            OperationGroupId = operationGroupId,

    //            OldPrice = oldPrice,

    //            NewPrice = newPrice,

    //            OldDiscountedPrice =
    //                oldDiscountedPrice,

    //            NewDiscountedPrice =
    //                newDiscountedPrice,

    //            OldUseCustomPrice =
    //                oldUseCustomPrice,

    //            NewUseCustomPrice =
    //                newUseCustomPrice,

    //            AppliedPercentage =
    //                IsPercentageChange(request.ChangeType)
    //                    ? request.Value
    //                    : null,

    //            AppliedAmount =
    //                IsFixedAmountChange(request.ChangeType)
    //                    ? request.Value
    //                    : null,

    //            ChangedAt = now,

    //            ChangedByUserId = actorUserId,

    //            ChangedByUserName = actorName,

    //            ProductSKU = variant.SKU,

    //            ProductTitle = variant.Product.Title,

    //            WarehouseCode = inventory?.Warehouse.Code,

    //            WarehouseTitle = inventory?.Warehouse.Title,

    //            Reason = request.Reason,

    //            InternalNotes = operationFingerprint,

    //            IsActive = true,

    //            IsDeleted = false
    //        };

    //        db.ProductPriceHistories.Add(history);


    //        // ======================================
    //        // Atomic Save
    //        // ======================================

    //        await db.SaveChangesAsync(ct);

    //        byte[]? rowVersion =
    //            request.PriceScope == PriceScope.Global
    //                ? variant.RowVersion
    //                : warehousePrice?.RowVersion;

    //        return MapPriceChange(
    //            history,
    //            request.OperationId,
    //            false,
    //            rowVersion);
    //    }


    //    // ==========================================
    //    // Calculate New Price Values
    //    // ==========================================

    //    private static (
    //        decimal Price,
    //        decimal? DiscountedPrice)
    //        CalculateNewPrices(
    //            PriceChangeRequest request,
    //            decimal? oldPrice,
    //            decimal? oldDiscountedPrice)
    //    {
    //        // Direct Price Operations

    //        if (IsDirectPriceChange(request.ChangeType))
    //        {
    //            if (request.ChangeType ==
    //                    PriceChangeType.InitialPrice &&
    //                oldPrice.HasValue &&
    //                oldPrice.Value > 0)
    //            {
    //                throw new InvalidOperationException(
    //                    "قیمت اولیه کالا قبلاً ثبت شده است.");
    //            }

    //            return (
    //                request.Price!.Value,
    //                request.DiscountedPrice
    //            );
    //        }

    //        if (!oldPrice.HasValue ||
    //            oldPrice.Value <= 0)
    //        {
    //            throw new InvalidOperationException(
    //                "ابتدا قیمت پایه کالا را تعیین کنید.");
    //        }

    //        decimal currentPrice = oldPrice.Value;

    //        decimal? currentDiscount =
    //            oldDiscountedPrice;

    //        decimal value = request.Value ?? 0m;


    //        switch (request.ChangeType)
    //        {
    //            // Percentage Increase

    //            case PriceChangeType.PercentageIncrease:

    //                currentPrice *=
    //                    1m + value / 100m;

    //                currentDiscount *=
    //                    1m + value / 100m;

    //                break;


    //            // Percentage Decrease

    //            case PriceChangeType.PercentageDecrease:

    //                currentPrice *=
    //                    1m - value / 100m;

    //                currentDiscount *=
    //                    1m - value / 100m;

    //                break;


    //            // Fixed Amount Increase

    //            case PriceChangeType.FixedAmountIncrease:

    //                currentPrice += value;

    //                currentDiscount += value;

    //                break;


    //            // Fixed Amount Decrease

    //            case PriceChangeType.FixedAmountDecrease:

    //                currentPrice -= value;

    //                currentDiscount -= value;

    //                break;


    //            // Apply Manual Discount

    //            case PriceChangeType.DiscountApplied:

    //                currentDiscount = value;

    //                break;


    //            // Remove Manual Discount

    //            case PriceChangeType.DiscountRemoved:

    //                currentDiscount = null;

    //                break;


    //            default:

    //                throw new InvalidOperationException(
    //                    "نوع عملیات قیمت‌گذاری نامعتبر است.");
    //        }

    //        return
    //        (
    //            RoundMoney(currentPrice),

    //            currentDiscount.HasValue
    //                ? RoundMoney(currentDiscount.Value)
    //                : null
    //        );
    //    }


    //    // ==========================================
    //    // Below-Cost Protection
    //    // ==========================================

    //    private static async Task
    //        ValidateManualPriceAgainstCostAsync(
    //            ApplicationDbContext db,
    //            int productVariantId,
    //            WarehouseInventory? inventory,
    //            decimal effectivePrice,
    //            CancellationToken ct)
    //    {
    //        // No sale is possible at a zero price.

    //        if (effectivePrice == 0)
    //            return;

    //        if (effectivePrice < 0)
    //        {
    //            throw new InvalidOperationException(
    //                "قیمت مؤثر کالا نامعتبر است.");
    //        }

    //        var query = db.WarehouseInventories
    //            .AsNoTracking()
    //            .Where(x =>
    //                x.ProductVariantId == productVariantId &&
    //                x.IsActive &&
    //                !x.IsDeleted &&
    //                x.Warehouse.IsActive &&
    //                !x.Warehouse.IsDeleted &&
    //                x.Stock > 0);

    //        if (inventory != null)
    //        {
    //            query = query.Where(
    //                x => x.Id == inventory.Id);
    //        }

    //        var costs = await query
    //            .Select(x => x.AverageCostPrice)
    //            .ToListAsync(ct);


    //        // Allow initial pricing before stocking.

    //        if (costs.Count == 0)
    //            return;


    //        // Unknown cost must not be treated as zero.

    //        if (costs.Any(x =>
    //            !x.HasValue || x.Value < 0))
    //        {
    //            throw new InvalidOperationException(
    //                "بهای خرید معتبر برای تمام موجودی‌های " +
    //                "مشمول قیمت‌گذاری ثبت نشده است.");
    //        }

    //        decimal costFloor =
    //            costs.Max(x => x!.Value);

    //        if (effectivePrice < costFloor)
    //        {
    //            throw new InvalidOperationException(
    //                "ثبت دستی قیمت زیر بهای خرید مجاز نیست.");
    //        }
    //    }


    //    // ==========================================
    //    // Validate Price Change Request
    //    // ==========================================

    //    private static void ValidatePriceChangeRequest(
    //        PriceChangeRequest request)
    //    {
    //        ArgumentNullException.ThrowIfNull(request);

    //        if (request.ProductVariantId <= 0 ||
    //            request.OperationId == Guid.Empty)
    //        {
    //            throw new ArgumentException(
    //                "اطلاعات عملیات قیمت‌گذاری نامعتبر است.");
    //        }


    //        // ======================================
    //        // Validate Price Scope
    //        // ======================================

    //        if (request.PriceScope == PriceScope.Global)
    //        {
    //            if (request.WarehouseInventoryId.HasValue)
    //            {
    //                throw new ArgumentException(
    //                    "قیمت عمومی نباید شناسه انبار داشته باشد.");
    //            }

    //            if (request.ExpectedRowVersion == null ||
    //                request.ExpectedRowVersion.Length != 8)
    //            {
    //                throw new ArgumentException(
    //                    "نسخه معتبر رکورد کالا الزامی است.");
    //            }
    //        }
    //        else if (request.PriceScope ==
    //                 PriceScope.Warehouse)
    //        {
    //            if (!request.WarehouseInventoryId.HasValue ||
    //                request.WarehouseInventoryId.Value <= 0)
    //            {
    //                throw new ArgumentException(
    //                    "شناسه موجودی انبار الزامی است.");
    //            }

    //            if (request.ExpectedRowVersion != null &&
    //                request.ExpectedRowVersion.Length != 8)
    //            {
    //                throw new ArgumentException(
    //                    "نسخه رکورد قیمت نامعتبر است.");
    //            }
    //        }
    //        else
    //        {
    //            throw new ArgumentException(
    //                "محدوده قیمت‌گذاری نامعتبر است.");
    //        }


    //        // ======================================
    //        // Validate Direct Price Changes
    //        // ======================================

    //        if (IsDirectPriceChange(request.ChangeType))
    //        {
    //            if (!request.Price.HasValue ||
    //                request.Value.HasValue)
    //            {
    //                throw new ArgumentException(
    //                    "اطلاعات تعیین مستقیم قیمت نامعتبر است.");
    //            }

    //            ValidatePricePair(
    //                request.Price.Value,
    //                request.DiscountedPrice);
    //        }
    //        else
    //        {
    //            if (request.Price.HasValue ||
    //                request.DiscountedPrice.HasValue)
    //            {
    //                throw new ArgumentException(
    //                    "قیمت مستقیم نباید هم‌زمان " +
    //                    "با عملیات محاسباتی ارسال شود.");
    //            }

    //            switch (request.ChangeType)
    //            {
    //                case PriceChangeType.PercentageIncrease:

    //                    ValidateChangeValue(
    //                        request.Value,
    //                        1000m);

    //                    break;


    //                case PriceChangeType.PercentageDecrease:

    //                    ValidateChangeValue(
    //                        request.Value,
    //                        99.99m);

    //                    break;


    //                case PriceChangeType.FixedAmountIncrease:
    //                case PriceChangeType.FixedAmountDecrease:
    //                case PriceChangeType.DiscountApplied:

    //                    ValidateChangeValue(
    //                        request.Value,
    //                        MaxMoney);

    //                    break;


    //                case PriceChangeType.DiscountRemoved:

    //                    if (request.Value.HasValue)
    //                    {
    //                        throw new ArgumentException(
    //                            "حذف تخفیف به مقدار عددی نیاز ندارد.");
    //                    }

    //                    break;


    //                case PriceChangeType.RevertToGlobalPrice:

    //                    if (request.PriceScope !=
    //                            PriceScope.Warehouse ||
    //                        request.Value.HasValue)
    //                    {
    //                        throw new ArgumentException(
    //                            "عملیات بازگشت به قیمت عمومی نامعتبر است.");
    //                    }

    //                    break;


    //                default:

    //                    throw new ArgumentException(
    //                        "نوع تغییر قیمت مجاز نیست.");
    //            }
    //        }

    //        ValidateLength(
    //            request.Reason,
    //            2000,
    //            nameof(request.Reason));
    //    }


    //    // ==========================================
    //    // Validate Price Pair
    //    // ==========================================

    //    private static void ValidatePricePair(
    //        decimal price,
    //        decimal? discountedPrice)
    //    {
    //        if (price <= 0 ||
    //            price > MaxMoney ||
    //            decimal.Round(price, 2) != price)
    //        {
    //            throw new ArgumentException(
    //                "قیمت پایه کالا نامعتبر است.");
    //        }

    //        if (discountedPrice.HasValue)
    //        {
    //            if (discountedPrice.Value <= 0 ||
    //                discountedPrice.Value > price ||
    //                decimal.Round(discountedPrice.Value, 2) !=
    //                    discountedPrice.Value)
    //            {
    //                throw new ArgumentException(
    //                    "قیمت تخفیف‌خورده کالا نامعتبر است.");
    //            }
    //        }
    //    }


    //    // ==========================================
    //    // Validate Numeric Change Value
    //    // ==========================================

    //    private static void ValidateChangeValue(
    //        decimal? value,
    //        decimal maximum)
    //    {
    //        if (!value.HasValue ||
    //            value.Value <= 0 ||
    //            value.Value > maximum ||
    //            decimal.Round(value.Value, 2) != value.Value)
    //        {
    //            throw new ArgumentException(
    //                "مقدار تغییر قیمت خارج از محدوده مجاز است.");
    //        }
    //    }


    //    // ==========================================
    //    // Price Change Classification
    //    // ==========================================

    //    private static bool IsDirectPriceChange(
    //        PriceChangeType type)
    //    {
    //        return type == PriceChangeType.InitialPrice ||
    //               type == PriceChangeType.ManualUpdate ||
    //               type == PriceChangeType.FixedPrice ||
    //               type == PriceChangeType.Correction;
    //    }

    //    private static bool IsPercentageChange(
    //        PriceChangeType type)
    //    {
    //        return type ==
    //                   PriceChangeType.PercentageIncrease ||
    //               type ==
    //                   PriceChangeType.PercentageDecrease;
    //    }

    //    private static bool IsFixedAmountChange(
    //        PriceChangeType type)
    //    {
    //        return type ==
    //                   PriceChangeType.FixedAmountIncrease ||
    //               type ==
    //                   PriceChangeType.FixedAmountDecrease;
    //    }


    //    // ==========================================
    //    // Financial Rounding
    //    // ==========================================

    //    private static decimal RoundMoney(decimal value)
    //    {
    //        return decimal.Round(
    //            value,
    //            2,
    //            MidpointRounding.AwayFromZero);
    //    }


    //    // ==========================================
    //    // Stable Price Operation Key
    //    // ==========================================

    //    private static string BuildPriceOperationKey(
    //        Guid operationId)
    //    {
    //        return "PRICE-" + operationId.ToString("N");
    //    }


    //    // ==========================================
    //    // Map Price Change Result
    //    // ==========================================

    //    private static PriceChangeResult MapPriceChange(
    //        ProductPriceHistory history,
    //        Guid operationId,
    //        bool isDuplicate,
    //        byte[]? rowVersion)
    //    {
    //        return new PriceChangeResult
    //        {
    //            OperationId = operationId,

    //            OperationGroupId =
    //                history.OperationGroupId,

    //            PriceHistoryId = history.Id,

    //            ProductVariantId =
    //                history.ProductVariantId,

    //            WarehouseInventoryId =
    //                history.WarehouseInventoryId,

    //            SKU = history.ProductSKU,

    //            ProductTitle = history.ProductTitle,

    //            PriceScope = history.PriceScope,

    //            ChangeType = history.ChangeType,

    //            OldPrice = history.OldPrice,

    //            OldDiscountedPrice =
    //                history.OldDiscountedPrice,

    //            NewPrice = history.NewPrice,

    //            NewDiscountedPrice =
    //                history.NewDiscountedPrice,

    //            OldUseCustomPrice =
    //                history.OldUseCustomPrice,

    //            NewUseCustomPrice =
    //                history.NewUseCustomPrice,

    //            ChangedAt = history.ChangedAt,

    //            IsDuplicateOperation = isDuplicate,

    //            RowVersion = isDuplicate
    //                ? null
    //                : rowVersion?.ToArray()
    //        };
    //    }
    //}
}
