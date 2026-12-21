#nullable enable annotations
using Gbook.Domain.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PooshakAhmadi.Application.Interfaces;
using PooshakAhmadi.Application.Inventory.DTOs;
using PooshakAhmadi.Domain.Entities;
using PooshakAhmadi.Domain.Enums;
using PooshakAhmadi.Infrastructure.Pricing;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace PooshakAhmadi.Infrastructure.Inventory
{
    public sealed partial class CentralInventoryService: ICentralInventoryService
    {
        // ==========================================
        // Dependencies
        // ==========================================

        private readonly IServiceScopeFactory _scopeFactory;

        private readonly SmartPricingOptions _smartOptions;

        private const int MaxBulkItems = 100;

        private const decimal MaxMoney =
            9999999999999999.99m;

        // ==========================================
        // Constructor
        // ==========================================

        public CentralInventoryService(
            IServiceScopeFactory scopeFactory,
            SmartPricingOptions smartOptions)
        {
            _scopeFactory = scopeFactory;
            _smartOptions = smartOptions;
        }

        // ==========================================
        // Internal Operation Mode
        // ==========================================

        private enum StockOperationMode
        {
            Increase = 1,
            Decrease = 2,
            Adjust = 3
        }

        // ==========================================
        // Get Inventory Balance
        // ==========================================

        public async Task<InventoryBalanceResult>
            GetBalanceAsync(
                int warehouseInventoryId,
                CancellationToken cancellationToken = default)
        {
            if (warehouseInventoryId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(warehouseInventoryId));
            }

            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var inventory = await db.WarehouseInventories
                .AsNoTracking()
                .Include(x => x.Warehouse)
                .Include(x => x.ProductVariant)
                    .ThenInclude(x => x.Product)
                .SingleOrDefaultAsync(
                    x => x.Id == warehouseInventoryId,
                    cancellationToken);

            if (inventory == null)
            {
                throw new KeyNotFoundException(
                    "رکورد موجودی انبار یافت نشد.");
            }

            return MapBalance(inventory);
        }

        // ==========================================
        // Get Product Inventory Across Warehouses
        // ==========================================

        public async Task<IReadOnlyList<InventoryBalanceResult>>
            GetProductInventoryAsync(
                int productVariantId,
                CancellationToken cancellationToken = default)
        {
            if (productVariantId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(productVariantId));
            }

            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var inventories = await db.WarehouseInventories
                .AsNoTracking()
                .Include(x => x.Warehouse)
                .Include(x => x.ProductVariant)
                    .ThenInclude(x => x.Product)
                .Where(x =>
                    x.ProductVariantId == productVariantId)
                .OrderByDescending(x => x.Warehouse.IsDefault)
                .ThenBy(x => x.Warehouse.FulfillmentPriority)
                .ThenBy(x => x.Id)
                .ToListAsync(cancellationToken);

            return inventories
                .Select(MapBalance)
                .ToList();
        }

        // ==========================================
        // Increase Stock
        // ==========================================

        public Task<StockOperationResult> IncreaseStockAsync(
            StockOperationRequest request,
            int actorUserId,
            CancellationToken cancellationToken = default)
        {
            return ExecuteSingleAsync(
                request,
                StockOperationMode.Increase,
                actorUserId,
                cancellationToken);
        }

        // ==========================================
        // Decrease Stock
        // ==========================================

        public Task<StockOperationResult> DecreaseStockAsync(
            StockOperationRequest request,
            int actorUserId,
            CancellationToken cancellationToken = default)
        {
            return ExecuteSingleAsync(
                request,
                StockOperationMode.Decrease,
                actorUserId,
                cancellationToken);
        }

        // ==========================================
        // Adjust Stock
        // ==========================================

        public Task<StockOperationResult> AdjustStockAsync(
            StockOperationRequest request,
            int actorUserId,
            CancellationToken cancellationToken = default)
        {
            return ExecuteSingleAsync(
                request,
                StockOperationMode.Adjust,
                actorUserId,
                cancellationToken);
        }

        // ==========================================
        // Execute Single Stock Operation
        // ==========================================

        private Task<StockOperationResult> ExecuteSingleAsync(
            StockOperationRequest request,
            StockOperationMode mode,
            int actorUserId,
            CancellationToken ct)
        {
            ValidateRequest(request, mode);

            return RunInTransactionAsync<StockOperationResult>(
                async (db, token) =>
                {
                    string? actorName =
                        await RequireManagerAsync(
                            db,
                            actorUserId,
                            token);

                    var result = await ExecuteCoreAsync(
                        db,
                        request,
                        mode,
                        null,
                        null,
                        actorUserId,
                        actorName,
                        token);


                    // ==================================
                    // Smart Pricing Integration
                    // ==================================

                    if (!result.IsDuplicateOperation)
                    {
                        await ReevaluateSmartPricingAsync(
                            db,
                            result.ProductVariantId,
                            token);
                    }

                    return result;
                },
                ct);
        }

        // ==========================================
        // Execute Bulk Stock Operations
        // ==========================================

        public Task<IReadOnlyList<StockOperationResult>>ExecuteBulkStockOperationAsync(BulkStockOperationRequest request, int actorUserId, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (request.OperationGroupId == Guid.Empty)
            {
                throw new ArgumentException(
                    "شناسه گروه عملیات الزامی است.");
            }

            if (request.Items == null ||
                request.Items.Count == 0 ||
                request.Items.Count > MaxBulkItems)
            {
                throw new ArgumentException(
                    "تعداد آیتم‌های عملیات گروهی نامعتبر است.");
            }

            ValidateLength(
                request.Description,
                2000,
                nameof(request.Description));

            var operationIds = new HashSet<Guid>();

            var inventoryIds = new HashSet<int>();

            foreach (var item in request.Items)
            {
                ArgumentNullException.ThrowIfNull(item);

                var mode = ResolveMode(item.TransactionType);

                ValidateRequest(item, mode);

                if (!operationIds.Add(item.OperationId))
                {
                    throw new ArgumentException(
                        "شناسه عملیات تکراری در درخواست گروهی.");
                }

                if (!inventoryIds.Add(item.WarehouseInventoryId))
                {
                    throw new ArgumentException(
                        "هر رکورد انبار فقط یک بار در " +
                        "عملیات گروهی قابل استفاده است.");
                }
            }

            return RunInTransactionAsync<
                IReadOnlyList<StockOperationResult>>(
                async (db, ct) =>
                {
                    string? actorName =
                        await RequireManagerAsync(
                            db, actorUserId, ct);

                    // کنترل استفاده مجدد از شناسه گروه

                    var previousKeys =
                        await db.InventoryTransactions
                            .IgnoreQueryFilters()
                            .AsNoTracking()
                            .Where(x =>
                                x.OperationGroupId ==
                                    request.OperationGroupId)
                            .Select(x => x.IdempotencyKey)
                            .ToListAsync(ct);

                    var requestedKeys = request.Items
                        .Select(x =>
                            BuildIdempotencyKey(x.OperationId))
                        .ToHashSet(StringComparer.Ordinal);

                    if (previousKeys.Count > 0 &&
                        !requestedKeys.SetEquals(previousKeys))
                    {
                        throw new InvalidOperationException(
                            "شناسه گروه قبلاً برای " +
                            "عملیات دیگری استفاده شده است.");
                    }

                    var results =
                        new List<StockOperationResult>();

                    // ترتیب ثابت پردازش برای کاهش احتمال Deadlock

                    foreach (var item in request.Items
                        .OrderBy(x => x.WarehouseInventoryId))
                    {
                        ct.ThrowIfCancellationRequested();

                        var result = await ExecuteCoreAsync(
                            db,
                            item,
                            ResolveMode(item.TransactionType),
                            request.OperationGroupId,
                            request.Description,
                            actorUserId,
                            actorName,
                            ct);

                        results.Add(result);
                    }

                    // ==========================================
                    // Reevaluate Affected Products Once Per Batch
                    // ==========================================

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
        // Core Stock Operation
        // ==========================================

        private async Task<StockOperationResult> ExecuteCoreAsync(
            ApplicationDbContext db,
            StockOperationRequest request,
            StockOperationMode mode,
            Guid? operationGroupId,
            string? groupDescription,
            int actorUserId,
            string? actorName,
            CancellationToken ct)
        {
            // ======================================
            // Idempotency
            // ======================================

            string idempotencyKey =
                BuildIdempotencyKey(request.OperationId);

            string transactionNumber =
                BuildTransactionNumber(
                    request,
                    mode,
                    operationGroupId,
                    groupDescription,
                    actorUserId);

            var previousTransaction =
                await db.InventoryTransactions
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .Include(x => x.WarehouseInventory)
                    .SingleOrDefaultAsync(
                        x => x.IdempotencyKey == idempotencyKey,
                        ct);

            if (previousTransaction != null)
            {
                if (previousTransaction.TransactionNumber !=
                        transactionNumber ||
                    previousTransaction.OperationGroupId !=
                        operationGroupId ||
                    previousTransaction.WarehouseInventoryId !=
                        request.WarehouseInventoryId ||
                    previousTransaction.PerformedByUserId !=
                        actorUserId)
                {
                    throw new InvalidOperationException(
                        "شناسه عملیات قبلاً برای درخواست " +
                        "دیگری استفاده شده است.");
                }

                return MapTransaction(
                    previousTransaction,
                    previousTransaction.WarehouseInventory,
                    request.OperationId,
                    true);
            }


            // ======================================
            // Load Inventory
            // ======================================

            var inventory = await db.WarehouseInventories
                .IgnoreQueryFilters()
                .Include(x => x.Warehouse)
                .Include(x => x.ProductVariant)
                    .ThenInclude(x => x.Product)
                .SingleOrDefaultAsync(
                    x => x.Id == request.WarehouseInventoryId,
                    ct);

            if (inventory == null)
            {
                throw new KeyNotFoundException(
                    "رکورد موجودی انبار یافت نشد.");
            }

            // ==========================================
            // Administrative Operations On Inactive Products
            // ==========================================

            // عملیات انبارداری مدیریتی روی محصول منتشرنشده
            // مجاز است، اما فروش و رزرو همچنان تابع
            // اعتبارسنجی‌های اصلی محصول باقی می‌مانند.

            bool allowInactiveProductForAdministrativeOperation =
                (
                    mode == StockOperationMode.Increase &&
                    (
                        request.TransactionType ==
                            InventoryTransactionType.OpeningStock ||

                        request.TransactionType ==
                            InventoryTransactionType.StockIn ||

                        request.TransactionType ==
                            InventoryTransactionType.PurchaseReceipt ||
                        request.TransactionType ==
                            InventoryTransactionType.CustomerReturn
                    )
                )
                ||
                (
                    mode == StockOperationMode.Decrease &&
                    request.TransactionType ==
                        InventoryTransactionType.StockOut
                )
                ||
                (
                    mode == StockOperationMode.Adjust &&
                    (
                        request.TransactionType ==
                            InventoryTransactionType.PositiveAdjustment ||

                        request.TransactionType ==
                            InventoryTransactionType.NegativeAdjustment ||

                        request.TransactionType ==
                            InventoryTransactionType.StocktakingAdjustment
                    )
                );

            // ==========================================
            // Administrative Disposal of Inactive SKU Stock
            // ==========================================

            bool allowInactiveVariantForAdministrativeOperation =
                request.TransactionType == InventoryTransactionType.CustomerReturn ||
                (
                    mode == StockOperationMode.Decrease &&
                    request.TransactionType ==
                        InventoryTransactionType.StockOut
                )
                ||
                (
                    mode == StockOperationMode.Adjust &&
                    (
                        request.TransactionType ==
                            InventoryTransactionType.NegativeAdjustment ||

                        request.TransactionType ==
                            InventoryTransactionType.StocktakingAdjustment
                    ) &&
                    request.Quantity < inventory.Stock
                );

            ValidateInventory(
                inventory,
                allowInactiveProductForAdministrativeOperation,
                allowInactiveVariantForAdministrativeOperation);

            //ValidateInventory(
            //    inventory,
            //    allowInactiveProductForAdministrativeOperation);

            CheckRowVersion(
                inventory.RowVersion,
                request.ExpectedRowVersion);


            // ======================================
            // Previous Inventory Snapshot
            // ======================================

            int stockBefore = inventory.Stock;

            int reservedBefore = inventory.ReservedStock;

            decimal? averageBefore =
                inventory.AverageCostPrice;


            // ======================================
            // Calculate Target Stock
            // ======================================

            long calculatedStock = mode switch
            {
                StockOperationMode.Increase =>
                    (long)stockBefore + request.Quantity,

                StockOperationMode.Decrease =>
                    (long)stockBefore - request.Quantity,

                StockOperationMode.Adjust =>
                    request.Quantity,

                _ => throw new InvalidOperationException(
                    "نوع عملیات موجودی نامعتبر است.")
            };


            // ======================================
            // Validate Target Stock Range
            // ======================================

            if (calculatedStock < 0 ||
                calculatedStock > int.MaxValue)
            {
                throw new InvalidOperationException(
                    "موجودی جدید خارج از محدوده مجاز است.");
            }

            int stockAfter = (int)calculatedStock;


            // ======================================
            // Protect Reserved Stock
            // ======================================

            // خروج مدیریتی نباید باعث مصرف
            // موجودی رزروشده سفارش‌ها شود.

            if (stockAfter < reservedBefore)
            {
                throw new InvalidOperationException(
                    "موجودی واقعی نمی‌تواند کمتر از " +
                    "موجودی رزروشده باشد.");
            }


            // ======================================
            // Calculate Stock Change
            // ======================================

            int stockChange = stockAfter - stockBefore;

            if (stockChange == 0)
            {
                throw new InvalidOperationException(
                    "عملیات هیچ تغییری در موجودی ایجاد نمی‌کند.");
            }


            // ======================================
            // Check Warehouse Permissions
            // ======================================

            ValidateWarehousePermissions(
                inventory,
                mode,
                request.TransactionType,
                stockChange);


            // ======================================
            // Opening Stock Validation
            // ======================================

            if (request.TransactionType ==
                    InventoryTransactionType.OpeningStock &&
                stockBefore != 0)
            {
                throw new InvalidOperationException(
                    "موجودی افتتاحیه فقط برای " +
                    "رکورد بدون موجودی قابل ثبت است.");
            }

            if (request.TransactionType ==
                InventoryTransactionType.OpeningStock)
            {
                bool hasHistory =
                    await db.InventoryTransactions
                        .IgnoreQueryFilters()
                        .AnyAsync(
                            x => x.WarehouseInventoryId == inventory.Id,
                            ct);

                if (hasHistory)
                {
                    throw new InvalidOperationException(
                        "موجودی افتتاحیه قبلاً ثبت شده " +
                        "یا رکورد دارای سابقه گردش است.");
                }
            }


            // ======================================
            // Resolve Transaction Type
            // ======================================

            var transactionType = request.TransactionType;

            if (mode == StockOperationMode.Adjust &&
                transactionType !=
                    InventoryTransactionType.StocktakingAdjustment)
            {
                transactionType = stockChange > 0
                    ? InventoryTransactionType.PositiveAdjustment
                    : InventoryTransactionType.NegativeAdjustment;
            }


            // ======================================
            // Calculate Average Cost
            // ======================================

            decimal? averageAfter = CalculateAverageCost(
                stockBefore,
                stockChange,
                averageBefore,
                request.UnitCost,
                mode);


            // ======================================
            // Apply Inventory Changes
            // ======================================

            DateTime now = DateTime.UtcNow;

            inventory.Stock = stockAfter;

            inventory.AverageCostPrice = averageAfter;

            if (stockChange > 0)
            {
                inventory.LastStockInAt = now;
            }
            else
            {
                inventory.LastStockOutAt = now;
            }


            // ======================================
            // Adjustment Dates
            // ======================================

            if (mode == StockOperationMode.Adjust)
            {
                inventory.LastAdjustmentAt = now;

                if (transactionType ==
                    InventoryTransactionType.StocktakingAdjustment)
                {
                    inventory.LastStocktakingAt = now;
                }
            }


            // ======================================
            // Last Purchase Price
            // ======================================

            if (transactionType ==
                    InventoryTransactionType.PurchaseReceipt &&
                request.UnitCost.HasValue)
            {
                inventory.LastPurchasePrice =
                    request.UnitCost.Value;
            }


            // ======================================
            // Cost Update Date
            // ======================================

            if (averageBefore != averageAfter ||
                (transactionType ==
                    InventoryTransactionType.PurchaseReceipt &&
                 request.UnitCost.HasValue))
            {
                inventory.LastCostUpdateAt = now;
            }


            // ======================================
            // Append-Only Inventory Ledger
            // ======================================

            var transaction = new InventoryTransaction
            {
                WarehouseInventoryId = inventory.Id,

                TransactionNumber = transactionNumber,

                IdempotencyKey = idempotencyKey,

                OperationGroupId = operationGroupId,

                TransactionType = transactionType,

                TransactionDate = now,

                StockBefore = stockBefore,

                StockChange = stockChange,

                StockAfter = stockAfter,

                ReservedStockBefore = reservedBefore,

                ReservedStockChange = 0,

                ReservedStockAfter = reservedBefore,

                UnitCost = request.UnitCost,

                AverageCostBefore = averageBefore,

                AverageCostAfter = averageAfter,

                ReferenceType = request.ReferenceType,

                ReferenceId = request.ReferenceId,

                ReferenceNumber = request.ReferenceNumber,

                PerformedByUserId = actorUserId,

                PerformedByUserName = actorName,

                ProductSKU =
                    inventory.ProductVariant.SKU,

                ProductTitle =
                    inventory.ProductVariant.Product.Title,

                WarehouseCode =
                    inventory.Warehouse.Code,

                WarehouseTitle =
                    inventory.Warehouse.Title,

                Description =
                    request.Description ?? groupDescription,

                InternalNotes =
                    request.InternalNotes,

                IsActive = true,

                IsDeleted = false
            };

            db.InventoryTransactions.Add(transaction);


            // ======================================
            // Atomic Save
            // ======================================

            await db.SaveChangesAsync(ct);

            return MapTransaction(
                transaction,
                inventory,
                request.OperationId,
                false);
        }

        // ==========================================
        // Weighted Average Cost
        // ==========================================

        private static decimal? CalculateAverageCost(
            int stockBefore,
            int stockChange,
            decimal? previousAverage,
            decimal? unitCost,
            StockOperationMode mode)
        {
            // خروج کالا میانگین بهای خرید را تغییر نمی‌دهد.

            if (stockChange < 0)
            {
                return previousAverage;
            }

            // اصلاح تعداد، معادل خرید جدید نیست.

            if (mode == StockOperationMode.Adjust)
            {
                return stockBefore > 0
                    ? previousAverage
                    : null;
            }

            // بهای تأمین نامشخص را صفر در نظر نمی‌گیریم.

            if (!unitCost.HasValue)
            {
                return null;
            }

            // شارژ موجودی از صفر

            if (stockBefore == 0)
            {
                return unitCost.Value;
            }

            // میانگین قبلی نامشخص است.

            if (!previousAverage.HasValue)
            {
                return null;
            }

            decimal previousValue =
                stockBefore * previousAverage.Value;

            decimal newValue =
                stockChange * unitCost.Value;

            long totalQuantity =
                (long)stockBefore + stockChange;

            decimal average =
                (previousValue + newValue) / totalQuantity;

            return decimal.Round(
                average,
                2,
                MidpointRounding.AwayFromZero);
        }

        // ==========================================
        // Inventory Validation
        // ==========================================

        private static void ValidateInventory(
            WarehouseInventory inventory,
            bool allowInactiveProductForStockEntry = false,
            bool allowInactiveVariantForAdministrativeOperation = false)
        {
            ArgumentNullException.ThrowIfNull(inventory);


            // ======================================
            // Warehouse Inventory
            // ======================================

            if (!inventory.IsActive ||
                inventory.IsDeleted)
            {
                throw new InvalidOperationException(
                    "رکورد موجودی فعال نیست.");
            }


            // ======================================
            // Warehouse
            // ======================================

            if (inventory.Warehouse == null ||
                !inventory.Warehouse.IsActive ||
                inventory.Warehouse.IsDeleted)
            {
                throw new InvalidOperationException(
                    "انبار موردنظر فعال نیست.");
            }


            // ======================================
            // Product Variant
            // ======================================

            if (inventory.ProductVariant == null ||
                inventory.ProductVariant.IsDeleted)
            {
                throw new InvalidOperationException(
                    "تنوع کالا معتبر نیست یا حذف شده است.");
            }

            if (!allowInactiveVariantForAdministrativeOperation &&
                !inventory.ProductVariant.IsActive)
            {
                throw new InvalidOperationException(
                    "تنوع کالا فعال نیست.");
            }


            // ======================================
            // Parent Product
            // ======================================

            var product = inventory.ProductVariant.Product;

            if (product == null ||
                product.IsDeleted)
            {
                throw new InvalidOperationException(
                    "محصول موردنظر معتبر نیست.");
            }

            if (!allowInactiveProductForStockEntry &&
                !product.IsActive)
            {
                throw new InvalidOperationException(
                    "محصول اصلی فعال نیست.");
            }


            // ======================================
            // Inventory Consistency
            // ======================================

            if (inventory.Stock < 0 ||
                inventory.ReservedStock < 0 ||
                inventory.ReservedStock > inventory.Stock)
            {
                throw new InvalidOperationException(
                    "اطلاعات فعلی موجودی انبار نامعتبر است.");
            }
        }

        // ==========================================
        // Warehouse Permissions
        // ==========================================

        private static void ValidateWarehousePermissions(
            WarehouseInventory inventory,
            StockOperationMode mode,
            InventoryTransactionType transactionType,
            int stockChange)
        {
            var warehouse = inventory.Warehouse;

            bool allowedStatus =
                warehouse.OperationalStatus ==
                    WarehouseOperationalStatus.Operational ||

                (mode == StockOperationMode.Adjust &&
                 warehouse.OperationalStatus ==
                    WarehouseOperationalStatus.Stocktaking);

            if (!allowedStatus)
            {
                throw new InvalidOperationException(
                    "وضعیت عملیاتی انبار اجازه " +
                    "انجام این عملیات را نمی‌دهد.");
            }

            if (mode == StockOperationMode.Adjust)
            {
                if (!warehouse.AllowStockAdjustment)
                {
                    throw new InvalidOperationException(
                        "اصلاح موجودی در این انبار مجاز نیست.");
                }

                return;
            }

            if (stockChange > 0 &&
                !warehouse.AllowStockIn)
            {
                throw new InvalidOperationException(
                    "ورود کالا به این انبار مجاز نیست.");
            }

            if (stockChange < 0 &&
                !warehouse.AllowStockOut)
            {
                throw new InvalidOperationException(
                    "خروج کالا از این انبار مجاز نیست.");
            }

            if (transactionType ==
                    InventoryTransactionType.CustomerReturn &&
                !warehouse.AllowReturns)
            {
                throw new InvalidOperationException(
                    "پذیرش کالای مرجوعی در انبار مجاز نیست.");
            }

            if (transactionType ==
                    InventoryTransactionType.InStoreSale &&
                (!warehouse.AllowInStoreSales ||
                 !inventory.AllowInStoreSales))
            {
                throw new InvalidOperationException(
                    "فروش حضوری این کالا مجاز نیست.");
            }
        }

        // ==========================================
        // Resolve Operation Mode
        // ==========================================

        private static StockOperationMode ResolveMode(
            InventoryTransactionType type)
        {
            return type switch
            {
                InventoryTransactionType.OpeningStock
                    or InventoryTransactionType.PurchaseReceipt
                    or InventoryTransactionType.StockIn
                    or InventoryTransactionType.CustomerReturn
                        => StockOperationMode.Increase,

                InventoryTransactionType.StockOut
                    or InventoryTransactionType.InStoreSale
                    or InventoryTransactionType.SupplierReturn
                    or InventoryTransactionType.DamagedStock
                    or InventoryTransactionType.LostStock
                        => StockOperationMode.Decrease,

                InventoryTransactionType.PositiveAdjustment
                    or InventoryTransactionType.NegativeAdjustment
                    or InventoryTransactionType.StocktakingAdjustment
                        => StockOperationMode.Adjust,

                _ => throw new ArgumentException(
                    "نوع گردش انبار برای این عملیات مجاز نیست.")
            };
        }

        // ==========================================
        // Request Validation
        // ==========================================

        private static void ValidateRequest(
            StockOperationRequest request,
            StockOperationMode mode)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (request.WarehouseInventoryId <= 0)
            {
                throw new ArgumentException(
                    "شناسه موجودی انبار نامعتبر است.");
            }

            if (request.OperationId == Guid.Empty)
            {
                throw new ArgumentException(
                    "شناسه یکتای عملیات الزامی است.");
            }

            if (ResolveMode(request.TransactionType) != mode)
            {
                throw new ArgumentException(
                    "نوع تراکنش با عملیات درخواستی مطابقت ندارد.");
            }

            if (request.Quantity < 0 ||
                (mode != StockOperationMode.Adjust &&
                 request.Quantity == 0))
            {
                throw new ArgumentException(
                    "تعداد کالا نامعتبر است.");
            }

            if (request.ExpectedRowVersion == null ||
                request.ExpectedRowVersion.Length != 8)
            {
                throw new ArgumentException(
                    "نسخه معتبر رکورد موجودی الزامی است.");
            }

            if (request.UnitCost.HasValue)
            {
                if (mode != StockOperationMode.Increase)
                {
                    throw new ArgumentException(
                        "بهای تأمین فقط هنگام افزایش " +
                        "موجودی قابل ثبت است.");
                }

                decimal cost = request.UnitCost.Value;

                if (cost < 0 ||
                    cost > MaxMoney ||
                    decimal.Round(cost, 2) != cost)
                {
                    throw new ArgumentException(
                        "بهای تأمین کالا نامعتبر است.");
                }
            }

            if (request.TransactionType ==
                    InventoryTransactionType.PurchaseReceipt &&
                !request.UnitCost.HasValue)
            {
                throw new ArgumentException(
                    "برای ثبت خرید، بهای تأمین الزامی است.");
            }

            if (!Enum.IsDefined(
                    typeof(InventoryReferenceType),
                    request.ReferenceType))
            {
                throw new ArgumentException(
                    "نوع مرجع عملیات نامعتبر است.");
            }

            if (request.ReferenceId.HasValue &&
                request.ReferenceId.Value <= 0)
            {
                throw new ArgumentException(
                    "شناسه مرجع عملیات نامعتبر است.");
            }

            ValidateLength(
                request.Description, 2000,
                nameof(request.Description));

            ValidateLength(
                request.InternalNotes, 2000,
                nameof(request.InternalNotes));

            ValidateLength(
                request.ReferenceNumber, 150,
                nameof(request.ReferenceNumber));
        }

        // ==========================================
        // String Length Validation
        // ==========================================

        private static void ValidateLength(
            string? value,
            int maxLength,
            string propertyName)
        {
            if (value != null &&
                value.Length > maxLength)
            {
                throw new ArgumentException(
                    "طول مقدار واردشده بیش از حد مجاز است.",
                    propertyName);
            }
        }

        // ==========================================
        // Optimistic Concurrency
        // ==========================================

        private static void CheckRowVersion(
            byte[]? actual,
            byte[] expected)
        {
            if (actual == null ||
                !actual.SequenceEqual(expected))
            {
                throw new DbUpdateConcurrencyException(
                    "موجودی کالا تغییر کرده است؛ " +
                    "اطلاعات را مجدداً بارگذاری کنید.");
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

            var roleNames =
                (_smartOptions.ManagerRoles ??
                 Array.Empty<string>())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim().ToUpperInvariant())
                .Distinct()
                .ToArray();

            var authorizedIds =
                from userRole in db.UserRoles

                join role in db.Roles
                    on userRole.RoleId equals role.Id

                where userRole.UserId == actorUserId &&
                      roleNames.Contains(role.NormalizedName!)

                select userRole.UserId;

            var user = await db.Users
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.Id == actorUserId &&
                         authorizedIds.Contains(x.Id),
                    ct);

            if (user == null)
            {
                throw new UnauthorizedAccessException(
                    "مجوز مدیریت عملیات انبار وجود ندارد.");
            }

            string? userName = user.UserName;

            return userName != null &&
                   userName.Length > 250
                ? userName.Substring(0, 250)
                : userName;
        }

        // ==========================================
        // Stable Idempotency Key
        // ==========================================

        private static string BuildIdempotencyKey(
            Guid operationId)
        {
            return "STOCK-" + operationId.ToString("N");
        }

        // ==========================================
        // Transaction Identity And Fingerprint
        // ==========================================

        private static string BuildTransactionNumber(
            StockOperationRequest request,
            StockOperationMode mode,
            Guid? operationGroupId,
            string? groupDescription,
            int actorUserId)
        {
            var payload = new
            {
                request.OperationId,
                request.WarehouseInventoryId,

                Mode = (int)mode,

                TransactionType =
                    (int)request.TransactionType,

                request.Quantity,
                request.UnitCost,

                ReferenceType =
                    (int)request.ReferenceType,

                request.ReferenceId,
                request.ReferenceNumber,
                request.ExpectedRowVersion,
                request.Description,
                request.InternalNotes,

                OperationGroupId = operationGroupId,

                GroupDescription = groupDescription,

                ActorUserId = actorUserId
            };

            byte[] bytes =
                JsonSerializer.SerializeToUtf8Bytes(payload);

            string fingerprint = Convert.ToHexString(
                SHA256.HashData(bytes));

            return "ST-" +
                request.OperationId.ToString("N") +
                "-" + fingerprint;
        }

        // ==========================================
        // Map Current Inventory Balance
        // ==========================================

        private static InventoryBalanceResult MapBalance(
            WarehouseInventory inventory)
        {
            return new InventoryBalanceResult
            {
                WarehouseInventoryId = inventory.Id,

                WarehouseId = inventory.WarehouseId,

                ProductVariantId = inventory.ProductVariantId,

                WarehouseCode = inventory.Warehouse.Code,

                WarehouseTitle = inventory.Warehouse.Title,

                ProductTitle =
                    inventory.ProductVariant.Product.Title,

                SKU = inventory.ProductVariant.SKU,

                Stock = inventory.Stock,

                ReservedStock = inventory.ReservedStock,

                LowStockThreshold =
                    inventory.LowStockThreshold,

                AverageCostPrice =
                    inventory.AverageCostPrice,

                LastPurchasePrice =
                    inventory.LastPurchasePrice,

                IsActive = inventory.IsActive,

                IsDeleted = inventory.IsDeleted,

                EnableStockAlerts =
                    inventory.EnableStockAlerts,

                RowVersion =
                    inventory.RowVersion?.ToArray()
            };
        }

        // ==========================================
        // Map Inventory Transaction
        // ==========================================

        private static StockOperationResult MapTransaction(
            InventoryTransaction transaction,
            WarehouseInventory inventory,
            Guid operationId,
            bool isDuplicate)
        {
            return new StockOperationResult
            {
                OperationId = operationId,

                TransactionId = transaction.Id,

                TransactionNumber =
                    transaction.TransactionNumber,

                WarehouseInventoryId = inventory.Id,

                WarehouseId = inventory.WarehouseId,

                ProductVariantId = inventory.ProductVariantId,

                TransactionType =
                    transaction.TransactionType,

                StockBefore = transaction.StockBefore,

                StockChange = transaction.StockChange,

                StockAfter = transaction.StockAfter,

                ReservedStockBefore =
                    transaction.ReservedStockBefore,

                ReservedStockAfter =
                    transaction.ReservedStockAfter,

                AverageCostBefore =
                    transaction.AverageCostBefore,

                AverageCostAfter =
                    transaction.AverageCostAfter,

                IsDuplicateOperation = isDuplicate,

                TransactionDate =
                    transaction.TransactionDate,

                RowVersion = isDuplicate
                    ? null
                    : inventory.RowVersion?.ToArray()
            };
        }

        // ==========================================
        // Execution Strategy & Database Transaction
        // ==========================================

        private async Task<T> RunInTransactionAsync<T>(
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

            return await strategy.ExecuteAsync<T>(async () =>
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

                var result = await operation(db, ct);

                await transaction.CommitAsync(ct);

                return result;
            });
        }
    }
}
