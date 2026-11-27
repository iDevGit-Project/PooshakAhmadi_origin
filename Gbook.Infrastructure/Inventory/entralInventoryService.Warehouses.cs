using Gbook.Domain.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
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
        // Initialize Warehouse Inventory
        // ==========================================

        public Task<InventoryBalanceResult>InitializeInventoryAsync(InitializeInventoryRequest request, int actorUserId, CancellationToken cancellationToken = default)
        {
            ValidateInitializeInventoryRequest(request);

            return RunInTransactionAsync<InventoryBalanceResult>(
                async (db, ct) =>
                {
                    await RequireManagerAsync(
                        db,
                        actorUserId,
                        ct);


                    // ==============================
                    // Load Warehouse
                    // ==============================

                    var warehouse = await db.Warehouses
                        .SingleOrDefaultAsync(
                            x =>
                                x.Id == request.WarehouseId &&
                                x.IsActive &&
                                !x.IsDeleted,
                            ct);

                    if (warehouse == null)
                    {
                        throw new InvalidOperationException(
                            "انبار موردنظر فعال یا معتبر نیست.");
                    }

                    if (warehouse.OperationalStatus !=
                            WarehouseOperationalStatus.Operational ||
                        !warehouse.AllowStockIn)
                    {
                        throw new InvalidOperationException(
                            "انبار اجازه ایجاد موجودی جدید ندارد.");
                    }


                    // ==========================================
                    // Validate Product Variant
                    // Allow inventory initialization for
                    // unpublished (inactive) products.
                    // ==========================================

                    var variant = await db.ProductVariants
                        .IgnoreQueryFilters()
                        .Include(x => x.Product)
                        .SingleOrDefaultAsync(
                            x =>
                                x.Id == request.ProductVariantId &&
                                x.IsActive &&
                                !x.IsDeleted,
                            ct);

                    if (variant == null ||
                        variant.Product == null ||
                        variant.Product.IsDeleted)
                    {
                        throw new InvalidOperationException(
                            "محصول یا تنوع کالا معتبر نیست.");
                    }


                    // ==============================
                    // Prevent Duplicate Inventory
                    // ==============================

                    var existing = await db.WarehouseInventories
                        .IgnoreQueryFilters()
                        .Include(x => x.Warehouse)
                        .Include(x => x.ProductVariant)
                            .ThenInclude(x => x.Product)
                        .SingleOrDefaultAsync(
                            x =>
                                x.WarehouseId == request.WarehouseId &&
                                x.ProductVariantId ==
                                    request.ProductVariantId,
                            ct);

                    if (existing != null)
                    {
                        if (existing.IsDeleted ||
                            !existing.IsActive)
                        {
                            throw new InvalidOperationException(
                                "رکورد موجودی از قبل وجود دارد و " +
                                "نیازمند فعال‌سازی یا بازیابی است.");
                        }

                        return MapBalance(existing);
                    }


                    // ==============================
                    // Create Initial Inventory
                    // ==============================

                    var inventory = new WarehouseInventory
                    {
                        WarehouseId = warehouse.Id,

                        Warehouse = warehouse,

                        ProductVariantId = variant.Id,

                        ProductVariant = variant,

                        Stock = 0,

                        ReservedStock = 0,

                        MinimumStock =
                            request.MinimumStock,

                        MaximumStock =
                            request.MaximumStock,

                        LowStockThreshold =
                            request.LowStockThreshold,

                        ReorderPoint =
                            request.ReorderPoint,

                        ReorderQuantity =
                            request.ReorderQuantity,

                        AllowOnlineSales =
                            request.AllowOnlineSales,

                        AllowInStoreSales =
                            request.AllowInStoreSales,

                        AllowReservation =
                            request.AllowReservation,

                        EnableStockAlerts =
                            request.EnableStockAlerts,

                        InternalNotes =
                            request.InternalNotes,

                        IsActive = true,

                        IsDeleted = false
                    };

                    db.WarehouseInventories.Add(inventory);

                    await db.SaveChangesAsync(ct);

                    return MapBalance(inventory);
                },
                cancellationToken);
        }


        // ==========================================
        // Set Default Warehouse
        // ==========================================

        public async Task SetDefaultWarehouseAsync(
            SetDefaultWarehouseRequest request,
            int actorUserId,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (request.WarehouseId <= 0 ||
                request.ExpectedRowVersion == null ||
                request.ExpectedRowVersion.Length != 8)
            {
                throw new ArgumentException(
                    "اطلاعات تعیین انبار پیش‌فرض نامعتبر است.");
            }

            await RunInTransactionAsync<bool>(
                async (db, ct) =>
                {
                    await RequireManagerAsync(
                        db,
                        actorUserId,
                        ct);


                    // ==============================
                    // Load Target Warehouse
                    // ==============================

                    var target = await db.Warehouses
                        .SingleOrDefaultAsync(
                            x =>
                                x.Id == request.WarehouseId &&
                                x.IsActive &&
                                !x.IsDeleted,
                            ct);

                    if (target == null)
                    {
                        throw new KeyNotFoundException(
                            "انبار موردنظر یافت نشد.");
                    }

                    if (target.OperationalStatus !=
                            WarehouseOperationalStatus.Operational ||
                        !target.AllowOnlineSales ||
                        !target.AllowReservation ||
                        !target.AllowStockOut)
                    {
                        throw new InvalidOperationException(
                            "انبار موردنظر شرایط انبار پیش‌فرض " +
                            "فروشگاه اینترنتی را ندارد.");
                    }

                    if (target.IsDefault)
                    {
                        return true;
                    }

                    CheckRowVersion(
                        target.RowVersion,
                        request.ExpectedRowVersion);


                    // ==============================
                    // Load Previous Default Warehouse
                    // ==============================

                    var oldDefaults = await db.Warehouses
                        .IgnoreQueryFilters()
                        .Where(x =>
                            x.IsDefault &&
                            x.Id != target.Id)
                        .ToListAsync(ct);


                    // ==============================
                    // Remove Previous Default
                    // ==============================

                    foreach (var warehouse in oldDefaults)
                    {
                        warehouse.IsDefault = false;
                    }

                    await db.SaveChangesAsync(ct);


                    // ==============================
                    // Assign New Default
                    // ==============================

                    target.IsDefault = true;

                    await db.SaveChangesAsync(ct);

                    return true;
                },
                cancellationToken);
        }


        // ==========================================
        // Select Fulfillment Warehouse
        // ==========================================

        public async Task<FulfillmentResult>
            SelectFulfillmentWarehouseAsync(
                FulfillmentRequest request,
                CancellationToken cancellationToken = default)
        {
            var requiredItems =
                NormalizeFulfillmentItems(request);


            // ======================================
            // Create Database Scope
            // ======================================

            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();


            // ======================================
            // Requested Variant IDs
            // ======================================

            var variantIds =
                requiredItems.Keys.ToArray();


            // ======================================
            // Load Eligible Warehouse Inventory
            // ======================================

            var inventories = await db.WarehouseInventories
                .AsNoTracking()
                .Include(x => x.Warehouse)
                .Include(x => x.ProductVariant)
                    .ThenInclude(x => x.Product)
                .Where(x =>
                    variantIds.Contains(x.ProductVariantId) &&

                    x.IsActive &&
                    !x.IsDeleted &&

                    x.AllowOnlineSales &&
                    x.AllowReservation &&

                    x.Warehouse.IsActive &&
                    !x.Warehouse.IsDeleted &&

                    x.Warehouse.OperationalStatus ==
                        WarehouseOperationalStatus.Operational &&

                    x.Warehouse.AllowOnlineSales &&
                    x.Warehouse.AllowReservation &&
                    x.Warehouse.AllowStockOut &&

                    x.ProductVariant.IsActive &&
                    !x.ProductVariant.IsDeleted &&

                    x.ProductVariant.Product.IsActive &&
                    !x.ProductVariant.Product.IsDeleted &&

                    x.Stock > x.ReservedStock)
                .ToListAsync(cancellationToken);


            // ======================================
            // Group Inventory By Warehouse
            // ======================================

            var candidates = inventories
                .GroupBy(x => x.WarehouseId)
                .OrderByDescending(g =>
                    g.First().Warehouse.IsDefault)
                .ThenBy(g =>
                    g.First().Warehouse.FulfillmentPriority)
                .ThenBy(g => g.Key);


            // ======================================
            // Find A Warehouse For Entire Order
            // ======================================

            foreach (var candidate in candidates)
            {
                var inventoryByVariant =
                    candidate.ToDictionary(
                        x => x.ProductVariantId);

                bool canFulfill = true;

                foreach (var item in requiredItems)
                {
                    if (!inventoryByVariant.TryGetValue(
                            item.Key,
                            out var inventory))
                    {
                        canFulfill = false;

                        break;
                    }

                    int available =
                        inventory.Stock -
                        inventory.ReservedStock;

                    if (available < item.Value)
                    {
                        canFulfill = false;

                        break;
                    }
                }

                if (!canFulfill)
                {
                    continue;
                }


                // ==================================
                // Create Fulfillment Result
                // ==================================

                var warehouse =
                    candidate.First().Warehouse;

                var resultItems =
                    new List<FulfillmentItemResult>();

                foreach (var item in requiredItems)
                {
                    var inventory =
                        inventoryByVariant[item.Key];

                    resultItems.Add(
                        new FulfillmentItemResult
                        {
                            WarehouseInventoryId =
                                inventory.Id,

                            ProductVariantId =
                                inventory.ProductVariantId,

                            RequestedQuantity =
                                item.Value,

                            AvailableQuantity =
                                inventory.Stock -
                                inventory.ReservedStock,

                            SKU =
                                inventory.ProductVariant.SKU
                        });
                }

                return new FulfillmentResult
                {
                    IsSuccessful = true,

                    WarehouseId = warehouse.Id,

                    WarehouseCode = warehouse.Code,

                    WarehouseTitle = warehouse.Title,

                    IsDefaultWarehouse =
                        warehouse.IsDefault,

                    FulfillmentPriority =
                        warehouse.FulfillmentPriority,

                    Items = resultItems,

                    Message =
                        "انبار مناسب برای تأمین سفارش انتخاب شد."
                };
            }


            // ======================================
            // No Eligible Warehouse
            // ======================================

            return new FulfillmentResult
            {
                IsSuccessful = false,

                Message =
                    "هیچ انبار واجد شرایطی قادر به تأمین " +
                    "تمام اقلام این سفارش نیست."
            };
        }


        // ==========================================
        // Validate Inventory Initialization
        // ==========================================

        private static void
            ValidateInitializeInventoryRequest(
                InitializeInventoryRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (request.WarehouseId <= 0 ||
                request.ProductVariantId <= 0)
            {
                throw new ArgumentException(
                    "شناسه انبار یا تنوع کالا نامعتبر است.");
            }

            if (request.MinimumStock < 0 ||
                request.LowStockThreshold < 0 ||
                request.ReorderPoint < 0 ||
                request.ReorderQuantity < 0)
            {
                throw new ArgumentException(
                    "مقادیر تنظیمات موجودی نامعتبر هستند.");
            }

            if (request.MaximumStock.HasValue &&
                request.MaximumStock.Value <
                    request.MinimumStock)
            {
                throw new ArgumentException(
                    "حداکثر موجودی نمی‌تواند کمتر از " +
                    "حداقل موجودی باشد.");
            }

            ValidateLength(
                request.InternalNotes,
                2000,
                nameof(request.InternalNotes));
        }


        // ==========================================
        // Normalize Fulfillment Items
        // ==========================================

        private static Dictionary<int, int>
            NormalizeFulfillmentItems(
                FulfillmentRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (request.Items == null ||
                request.Items.Count == 0 ||
                request.Items.Count > MaxBulkItems)
            {
                throw new ArgumentException(
                    "اقلام درخواست تأمین سفارش نامعتبر هستند.");
            }

            var normalized =
                new Dictionary<int, int>();

            foreach (var item in request.Items)
            {
                ArgumentNullException.ThrowIfNull(item);

                if (item.ProductVariantId <= 0 ||
                    item.Quantity <= 0)
                {
                    throw new ArgumentException(
                        "شناسه کالا یا تعداد درخواستی نامعتبر است.");
                }

                normalized.TryGetValue(
                    item.ProductVariantId,
                    out int current);

                long total =
                    (long)current + item.Quantity;

                if (total > int.MaxValue)
                {
                    throw new ArgumentException(
                        "تعداد درخواستی کالا خارج از محدوده مجاز است.");
                }

                normalized[item.ProductVariantId] =
                    (int)total;
            }

            return normalized;
        }
    }
}
