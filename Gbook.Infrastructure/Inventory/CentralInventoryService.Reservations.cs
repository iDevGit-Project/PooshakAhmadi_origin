#nullable enable annotations
using Gbook.Domain.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PooshakAhmadi.Application.Inventory.DTOs;
using PooshakAhmadi.Domain.Entities;
using PooshakAhmadi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace PooshakAhmadi.Infrastructure.Inventory
{
    public sealed partial class CentralInventoryService
    {
        // ==========================================
        // Reserve Single Inventory Item
        // ==========================================

        public Task<InventoryReservationResult> ReserveAsync(
            InventoryReservationRequest request,
            int? actorUserId = null,
            CancellationToken cancellationToken = default)
        {
            ValidateReservationRequest(request);

            return RunInTransactionAsync(
                async (db, ct) =>
                {
                    var options = GetReservationOptions();

                    var actorName = await GetReservationActorAsync(
                        db, actorUserId, ct);

                    return await ReserveCoreAsync(
                        db,
                        request,
                        null,
                        DateTime.UtcNow,
                        options,
                        actorUserId,
                        actorName,
                        ct);
                },
                cancellationToken);
        }


        // ==========================================
        // Reserve All Order Items
        // ==========================================

        public Task<IReadOnlyList<InventoryReservationResult>>
            ReserveGroupAsync(
                ReservationGroupRequest request,
                int? actorUserId = null,
                CancellationToken cancellationToken = default)
        {
            ValidateGroupRequest(request);
            return RunInTransactionAsync(
                (db, ct) => ReserveValidatedGroupAsync(db, request, actorUserId, ct), cancellationToken);
        }

        internal Task<IReadOnlyList<InventoryReservationResult>> ReserveGroupInTransactionAsync(
            ApplicationDbContext db, ReservationGroupRequest request, CancellationToken ct)
        {
            ValidateGroupRequest(request);
            if (db.Database.CurrentTransaction == null)
                throw new InvalidOperationException("رزرو سفارش به تراکنش فعال نیاز دارد.");
            return ReserveValidatedGroupAsync(db, request, null, ct);
        }

        private static void ValidateGroupRequest(ReservationGroupRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (request.ReservationGroupId == Guid.Empty ||
                request.Items == null ||
                request.Items.Count == 0 ||
                request.Items.Count > MaxBulkItems)
            {
                throw new ArgumentException(
                    "اطلاعات گروه رزرو نامعتبر است.");
            }

            foreach (var item in request.Items)
            {
                ValidateReservationRequest(item);
            }

            if (request.Items.Select(x => x.OperationId)
                    .Distinct().Count() != request.Items.Count ||
                request.Items.Select(x => x.WarehouseInventoryId)
                    .Distinct().Count() != request.Items.Count)
            {
                throw new ArgumentException(
                    "آیتم یا شناسه عملیات تکراری است.");
            }

            if (request.Items.Select(x => x.OrderId)
                    .Distinct().Count() != 1 ||
                request.Items.Select(x => x.OrderNumber)
                    .Distinct().Count() != 1)
            {
                throw new ArgumentException(
                    "تمام اقلام باید متعلق به یک سفارش باشند.");
            }

        }

        private async Task<IReadOnlyList<InventoryReservationResult>> ReserveValidatedGroupAsync(
            ApplicationDbContext db, ReservationGroupRequest request, int? actorUserId, CancellationToken ct)
        {
            var options = GetReservationOptions();

            var actorName = await GetReservationActorAsync(
                db, actorUserId, ct);

            var existingKeys =
                await db.InventoryReservations
                    .IgnoreQueryFilters()
                    .Where(x =>
                        x.ReservationGroupId ==
                            request.ReservationGroupId)
                    .Select(x => x.IdempotencyKey)
                    .ToListAsync(ct);

            if (existingKeys.Count > 0 &&
                !existingKeys.ToHashSet().SetEquals(
                    request.Items.Select(x =>
                        ReservationKey(x.OperationId))))
            {
                throw new InvalidOperationException(
                    "شناسه گروه رزرو قبلاً استفاده شده است.");
            }

            var results =
                new List<InventoryReservationResult>();

            DateTime now = DateTime.UtcNow;

            foreach (var item in request.Items
                .OrderBy(x => x.WarehouseInventoryId))
            {
                results.Add(await ReserveCoreAsync(
                    db,
                    item,
                    request.ReservationGroupId,
                    now,
                    options,
                    actorUserId,
                    actorName,
                    ct));
            }

            return results;
        }


        // ==========================================
        // Core Reservation Operation
        // ==========================================

        private async Task<InventoryReservationResult>
            ReserveCoreAsync(
                ApplicationDbContext db,
                InventoryReservationRequest request,
                Guid? groupId,
                DateTime now,
                InventoryReservationOptions options,
                int? actorUserId,
                string? actorName,
                CancellationToken ct)
        {
            string key = ReservationKey(
                request.OperationId);

            string fingerprint = Fingerprint(new
            {
                request,
                groupId,
                actorUserId
            });

            string transactionNumber =
                "RSV-" + fingerprint;

            var existing = await db.InventoryReservations
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Include(x => x.WarehouseInventory)
                .SingleOrDefaultAsync(
                    x => x.IdempotencyKey == key,
                    ct);

            if (existing != null)
            {
                bool sameOperation =
                    await db.InventoryTransactions
                        .IgnoreQueryFilters()
                        .AnyAsync(x =>
                            x.IdempotencyKey == key &&
                            x.TransactionNumber == transactionNumber,
                            ct);

                if (!sameOperation)
                {
                    throw new InvalidOperationException(
                        "شناسه رزرو برای درخواست دیگری استفاده شده است.");
                }

                return MapReservation(
                    existing,
                    existing.WarehouseInventory,
                    true);
            }


            // ======================================
            // Load Current Inventory
            // ======================================

            var inventory = await LoadReservationInventoryAsync(
                db,
                request.WarehouseInventoryId,
                ct);

            ValidateInventory(inventory);

            var warehouse = inventory.Warehouse;

            if (warehouse.OperationalStatus !=
                    WarehouseOperationalStatus.Operational ||
                !warehouse.AllowOnlineSales ||
                !warehouse.AllowReservation ||
                !warehouse.AllowStockOut ||
                !inventory.AllowOnlineSales ||
                !inventory.AllowReservation)
            {
                throw new InvalidOperationException(
                    "رزرو کالا در این انبار مجاز نیست.");
            }

            if (inventory.Stock - inventory.ReservedStock <
                request.Quantity)
            {
                throw new InvalidOperationException(
                    "موجودی قابل فروش کافی نیست.");
            }


            // ======================================
            // Create Reservation
            // ======================================

            var reservation = new InventoryReservation
            {
                WarehouseInventoryId = inventory.Id,

                ReservationNumber =
                    "RSV-" + request.OperationId.ToString("N"),

                IdempotencyKey = key,

                ReservationGroupId = groupId,

                ReferenceType =
                    InventoryReferenceType.OnlineOrder,

                ReferenceId = request.OrderId,

                ReferenceNumber = request.OrderNumber,

                Quantity = request.Quantity,

                Status = InventoryReservationStatus.Active,

                ReservedAt = now,

                ExpiresAt = now.Add(
                    options.ReservationDuration),

                ReservedByUserId = actorUserId,

                ProductSKU = inventory.ProductVariant.SKU,

                ProductTitle =
                    inventory.ProductVariant.Product.Title,

                Description = request.Description
            };

            db.InventoryReservations.Add(reservation);

            int reservedBefore = inventory.ReservedStock;

            inventory.ReservedStock += request.Quantity;

            await db.SaveChangesAsync(ct);


            // ======================================
            // Append Inventory Ledger
            // ======================================

            AddReservationLedger(
                db,
                inventory,
                reservation,
                InventoryTransactionType.Reservation,
                inventory.Stock,
                reservedBefore,
                key,
                transactionNumber,
                groupId,
                actorUserId,
                actorName,
                request.Description,
                now);

            await db.SaveChangesAsync(ct);

            return MapReservation(
                reservation,
                inventory,
                false);
        }


        // ==========================================
        // Release Reservation
        // ==========================================

        public Task<InventoryReservationResult>
            ReleaseReservationAsync(
                ReservationCompletionRequest request,
                int? actorUserId = null,
                CancellationToken cancellationToken = default)
        {
            return CompleteReservationAsync(
                request,
                InventoryReservationStatus.Released,
                actorUserId,
                cancellationToken);
        }


        // ==========================================
        // Cancel Reservation
        // ==========================================

        public Task<InventoryReservationResult>
            CancelReservationAsync(
                ReservationCompletionRequest request,
                int? actorUserId = null,
                CancellationToken cancellationToken = default)
        {
            return CompleteReservationAsync(
                request,
                InventoryReservationStatus.Cancelled,
                actorUserId,
                cancellationToken);
        }


        // ==========================================
        // Commit Reservation
        // ==========================================

        public Task<InventoryReservationResult>
            CommitReservationAsync(
                ReservationCompletionRequest request,
                int? actorUserId = null,
                CancellationToken cancellationToken = default)
        {
            return CompleteReservationAsync(
                request,
                InventoryReservationStatus.Committed,
                actorUserId,
                cancellationToken);
        }


        // ==========================================
        // Complete Individual Reservation
        // ==========================================

        private Task<InventoryReservationResult>
            CompleteReservationAsync(
                ReservationCompletionRequest request,
                InventoryReservationStatus targetStatus,
                int? actorUserId,
                CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (request.ReservationId <= 0 ||
                request.OperationId == Guid.Empty ||
                request.ExpectedRowVersion == null ||
                request.ExpectedRowVersion.Length != 8)
            {
                throw new ArgumentException(
                    "اطلاعات تکمیل رزرو نامعتبر است.");
            }

            ValidateLength(
                request.Reason,
                1000,
                nameof(request.Reason));

            return RunInTransactionAsync<InventoryReservationResult>(
                async (db, token) =>
                {
                    var actorName =
                        await GetReservationActorAsync(
                            db,
                            actorUserId,
                            token);

                    var reservation =
                        await db.InventoryReservations
                            .SingleAsync(x =>
                                x.Id == request.ReservationId,
                                token);

                    if (reservation.ReservationGroupId.HasValue &&
                        targetStatus ==
                            InventoryReservationStatus.Committed)
                    {
                        throw new InvalidOperationException(
                            "رزرو گروهی باید به‌صورت یکپارچه قطعی شود.");
                    }

                    string key = "RVC-" +
                        request.OperationId.ToString("N");

                    string number = "RVC-" + Fingerprint(new
                    {
                        request,
                        targetStatus,
                        actorUserId
                    });


                    // ==================================
                    // Complete Reservation
                    // ==================================

                    var result = await CompleteReservationCoreAsync(
                        db,
                        reservation,
                        targetStatus,
                        key,
                        number,
                        request.ExpectedRowVersion,
                        actorUserId,
                        actorName,
                        request.Reason,
                        null,
                        DateTime.UtcNow,
                        token);


                    // ==================================
                    // Reevaluate After Confirmed Sale
                    // ==================================

                    if (targetStatus ==
                            InventoryReservationStatus.Committed &&
                        !result.IsDuplicateOperation)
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
        // Atomic Group Commit
        // ==========================================

        public Task<IReadOnlyList<InventoryReservationResult>>
            CommitReservationGroupAsync(
                Guid reservationGroupId,
                Guid operationGroupId,
                CancellationToken cancellationToken = default)
        {
            if (reservationGroupId == Guid.Empty ||
                operationGroupId == Guid.Empty)
            {
                throw new ArgumentException(
                    "شناسه گروه عملیات نامعتبر است.");
            }

            return RunInTransactionAsync<IReadOnlyList<InventoryReservationResult>>(
                (db, ct) => CompleteGroupInTransactionAsync(db, reservationGroupId, operationGroupId,
                    InventoryReservationStatus.Committed, ct), cancellationToken);
        }

        internal async Task<IReadOnlyList<InventoryReservationResult>> CompleteGroupInTransactionAsync(
            ApplicationDbContext db, Guid reservationGroupId, Guid operationGroupId,
            InventoryReservationStatus target, CancellationToken ct)
        {
            if (db.Database.CurrentTransaction == null)
                throw new InvalidOperationException("تکمیل گروه رزرو به تراکنش فعال نیاز دارد.");
            if (target is not (InventoryReservationStatus.Committed or InventoryReservationStatus.Released))
                throw new ArgumentOutOfRangeException(nameof(target));

            bool commit = target == InventoryReservationStatus.Committed;
            string prefix = commit ? "RGC" : "RGR";
            var reservations =
                await db.InventoryReservations
                    .Where(x =>
                        x.ReservationGroupId ==
                            reservationGroupId)
                    .OrderBy(x => x.WarehouseInventoryId)
                    .ThenBy(x => x.Id)
                    .ToListAsync(ct);

            if (reservations.Count == 0)
            {
                throw new KeyNotFoundException(
                    "گروه رزرو یافت نشد.");
            }

            DateTime now = DateTime.UtcNow;

            var results =
                new List<InventoryReservationResult>();


            // ==================================
            // Complete All Reservations
            // ==================================

            foreach (var reservation in reservations)
            {
                ct.ThrowIfCancellationRequested();

                string key =
                    $"{prefix}-{operationGroupId:N}-{reservation.Id}";

                string number = prefix + "-" +
                    Fingerprint(new
                    {
                        reservationGroupId,
                        operationGroupId,
                        reservation.Id
                    });

                results.Add(
                    await CompleteReservationCoreAsync(
                        db,
                        reservation,
                        target,
                        key,
                        number,
                        null,
                        null,
                        "System",
                        commit ? "قطعی‌کردن گروه رزرو سفارش" : "آزادسازی رزرو سفارش پرداخت‌نشده",
                        operationGroupId,
                        now,
                        ct));
            }


            // ==================================
            // Reevaluate After Atomic Order Completion
            // ==================================

            await ReevaluateSmartPricingAsync(
                db,
                results
                    .Where(x => !x.IsDuplicateOperation)
                    .Select(x => x.ProductVariantId),
                ct);


            return results;
        }


        // ==========================================
        // Core Reservation Completion
        // ==========================================

        private async Task<InventoryReservationResult>
            CompleteReservationCoreAsync(
                ApplicationDbContext db,
                InventoryReservation reservation,
                InventoryReservationStatus targetStatus,
                string key,
                string transactionNumber,
                byte[]? expectedRowVersion,
                int? actorUserId,
                string? actorName,
                string? reason,
                Guid? operationGroupId,
                DateTime now,
                CancellationToken ct)
        {
            var inventory = await LoadReservationInventoryAsync(
                db,
                reservation.WarehouseInventoryId,
                ct,
                true);

            var previousTransaction =
                await db.InventoryTransactions
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        x => x.IdempotencyKey == key,
                        ct);

            if (previousTransaction != null)
            {
                if (previousTransaction.TransactionNumber !=
                    transactionNumber ||
                    previousTransaction.ReferenceId != reservation.Id)
                {
                    throw new InvalidOperationException(
                        "شناسه عملیات تکمیل رزرو تکراری است.");
                }

                return MapReservation(
                    reservation,
                    inventory,
                    true);
            }

            if (expectedRowVersion != null)
            {
                CheckRowVersion(
                    reservation.RowVersion,
                    expectedRowVersion);
            }

            if (reservation.Status !=
                InventoryReservationStatus.Active)
            {
                throw new InvalidOperationException(
                    "رزرو قبلاً خاتمه یافته است.");
            }

            if (targetStatus ==
                    InventoryReservationStatus.Committed &&
                reservation.ExpiresAt <= now)
            {
                throw new InvalidOperationException(
                    "مهلت اعتبار رزرو به پایان رسیده است.");
            }

            if (targetStatus ==
                    InventoryReservationStatus.Expired &&
                reservation.ExpiresAt > now)
            {
                throw new InvalidOperationException(
                    "رزرو هنوز دارای اعتبار است.");
            }

            if (reservation.Quantity <= 0 ||
                inventory.ReservedStock < reservation.Quantity ||
                inventory.ReservedStock > inventory.Stock)
            {
                throw new InvalidOperationException(
                    "مغایرت در اطلاعات موجودی رزروشده.");
            }

            int stockBefore = inventory.Stock;

            int reservedBefore = inventory.ReservedStock;

            var transactionType =
                InventoryTransactionType.ReservationRelease;

            if (targetStatus ==
                InventoryReservationStatus.Committed)
            {
                inventory.Stock -= reservation.Quantity;

                inventory.LastStockOutAt = now;

                reservation.CommittedAt = now;

                transactionType =
                    InventoryTransactionType.ReservationCommit;
            }
            else if (targetStatus ==
                InventoryReservationStatus.Released)
            {
                reservation.ReleasedAt = now;
            }
            else if (targetStatus ==
                InventoryReservationStatus.Cancelled)
            {
                reservation.CancelledAt = now;
            }
            else if (targetStatus ==
                InventoryReservationStatus.Expired)
            {
                reservation.ExpiredAt = now;
            }
            else
            {
                throw new InvalidOperationException(
                    "وضعیت نهایی رزرو نامعتبر است.");
            }

            inventory.ReservedStock -= reservation.Quantity;

            reservation.Status = targetStatus;

            reservation.CompletionReason = reason;

            AddReservationLedger(
                db,
                inventory,
                reservation,
                transactionType,
                stockBefore,
                reservedBefore,
                key,
                transactionNumber,
                operationGroupId,
                actorUserId,
                actorName,
                reason,
                now);

            await db.SaveChangesAsync(ct);

            return MapReservation(
                reservation,
                inventory,
                false);
        }


        // ==========================================
        // Expire Reservations
        // ==========================================

        public Task<int> ExpireReservationsAsync(
            CancellationToken cancellationToken = default)
        {
            return RunInTransactionAsync(
                async (db, ct) =>
                {
                    var options = GetReservationOptions();

                    DateTime now = DateTime.UtcNow;

                    int batchSize = Math.Clamp(
                        options.ExpirationBatchSize,
                        1,
                        500);

                    var reservations =
                        await db.InventoryReservations
                            .Where(x =>
                                x.Status ==
                                    InventoryReservationStatus.Active &&
                                x.ExpiresAt <= now)
                            .OrderBy(x => x.ExpiresAt)
                            .ThenBy(x => x.Id)
                            .Take(batchSize)
                            .ToListAsync(ct);

                    foreach (var reservation in reservations
                        .OrderBy(x => x.WarehouseInventoryId)
                        .ThenBy(x => x.Id))
                    {
                        string key = $"EXP-{reservation.Id}";

                        await CompleteReservationCoreAsync(
                            db,
                            reservation,
                            InventoryReservationStatus.Expired,
                            key,
                            key,
                            null,
                            null,
                            "System",
                            "پایان مهلت رزرو موجودی",
                            null,
                            now,
                            ct);
                    }

                    return reservations.Count;
                },
                cancellationToken);
        }


        // ==========================================
        // Inventory Loader
        // ==========================================

        private static async Task<WarehouseInventory>
            LoadReservationInventoryAsync(
                ApplicationDbContext db,
                int inventoryId,
                CancellationToken ct,
                bool includeArchived = false)
        {
            var query = db.WarehouseInventories
                .Include(x => x.Warehouse)
                .Include(x => x.ProductVariant)
                    .ThenInclude(x => x.Product)
                .AsQueryable();

            if (includeArchived)
            {
                query = query.IgnoreQueryFilters();
            }

            return await query.SingleOrDefaultAsync(
                x => x.Id == inventoryId,
                ct)

                ?? throw new KeyNotFoundException(
                    "رکورد موجودی انبار یافت نشد.");
        }


        // ==========================================
        // Append-Only Reservation Ledger
        // ==========================================

        private static void AddReservationLedger(
            ApplicationDbContext db,
            WarehouseInventory inventory,
            InventoryReservation reservation,
            InventoryTransactionType transactionType,
            int stockBefore,
            int reservedBefore,
            string key,
            string transactionNumber,
            Guid? groupId,
            int? actorUserId,
            string? actorName,
            string? reason,
            DateTime now)
        {
            db.InventoryTransactions.Add(
                new InventoryTransaction
                {
                    WarehouseInventoryId = inventory.Id,

                    TransactionNumber = transactionNumber,

                    IdempotencyKey = key,

                    OperationGroupId = groupId,

                    TransactionType = transactionType,

                    TransactionDate = now,

                    StockBefore = stockBefore,

                    StockChange =
                        inventory.Stock - stockBefore,

                    StockAfter = inventory.Stock,

                    ReservedStockBefore = reservedBefore,

                    ReservedStockChange =
                        inventory.ReservedStock - reservedBefore,

                    ReservedStockAfter =
                        inventory.ReservedStock,

                    UnitCost = inventory.AverageCostPrice,

                    AverageCostBefore =
                        inventory.AverageCostPrice,

                    AverageCostAfter =
                        inventory.AverageCostPrice,

                    ReferenceType =
                        InventoryReferenceType.InventoryReservation,

                    ReferenceId = reservation.Id,

                    ReferenceNumber =
                        reservation.ReservationNumber,

                    PerformedByUserId = actorUserId,

                    PerformedByUserName = actorName,

                    ProductSKU =
                        reservation.ProductSKU,

                    ProductTitle =
                        reservation.ProductTitle,

                    WarehouseCode =
                        inventory.Warehouse.Code,

                    WarehouseTitle =
                        inventory.Warehouse.Title,

                    Description = reason,

                    IsActive = true,

                    IsDeleted = false
                });
        }


        // ==========================================
        // Request Validation
        // ==========================================

        private static void ValidateReservationRequest(
            InventoryReservationRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (request.WarehouseInventoryId <= 0 ||
                request.Quantity <= 0 ||
                request.OperationId == Guid.Empty)
            {
                throw new ArgumentException(
                    "اطلاعات درخواست رزرو نامعتبر است.");
            }

            if (request.OrderId.HasValue &&
                request.OrderId.Value <= 0)
            {
                throw new ArgumentException(
                    "شناسه سفارش نامعتبر است.");
            }

            ValidateLength(
                request.OrderNumber,
                150,
                nameof(request.OrderNumber));

            ValidateLength(
                request.Description,
                1000,
                nameof(request.Description));
        }


        // ==========================================
        // Resolve Reservation Actor
        // ==========================================

        private static async Task<string?>
            GetReservationActorAsync(
                ApplicationDbContext db,
                int? actorUserId,
                CancellationToken ct)
        {
            if (!actorUserId.HasValue)
                return "System";

            var user = await db.Users
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.Id == actorUserId.Value,
                    ct);

            if (user == null)
            {
                throw new UnauthorizedAccessException(
                    "کاربر انجام‌دهنده عملیات معتبر نیست.");
            }

            string? name = user.UserName;

            return name != null && name.Length > 250
                ? name.Substring(0, 250)
                : name;
        }


        // ==========================================
        // Resolve Reservation Options
        // ==========================================

        private InventoryReservationOptions
            GetReservationOptions()
        {
            using var scope = _scopeFactory.CreateScope();

            var options = scope.ServiceProvider
                .GetRequiredService<
                    InventoryReservationOptions>();

            if (options.ReservationDuration <= TimeSpan.Zero ||
                options.ReservationDuration > TimeSpan.FromHours(24))
            {
                throw new InvalidOperationException(
                    "مدت اعتبار رزرو نامعتبر است.");
            }

            return options;
        }


        // ==========================================
        // Idempotency Helpers
        // ==========================================

        private static string ReservationKey(Guid operationId)
        {
            return "RSV-" + operationId.ToString("N");
        }

        private static string Fingerprint(object payload)
        {
            return Convert.ToHexString(
                SHA256.HashData(
                    JsonSerializer.SerializeToUtf8Bytes(payload)));
        }


        // ==========================================
        // Map Reservation Result
        // ==========================================

        private static InventoryReservationResult
            MapReservation(
                InventoryReservation reservation,
                WarehouseInventory inventory,
                bool isDuplicate)
        {
            return new InventoryReservationResult
            {
                ReservationId = reservation.Id,

                ReservationNumber =
                    reservation.ReservationNumber,

                ReservationGroupId =
                    reservation.ReservationGroupId,

                WarehouseInventoryId =
                    inventory.Id,

                WarehouseId =
                    inventory.WarehouseId,

                ProductVariantId =
                    inventory.ProductVariantId,

                Quantity = reservation.Quantity,

                Status = reservation.Status,

                ReservedAt = reservation.ReservedAt,

                ExpiresAt = reservation.ExpiresAt,

                CommittedAt = reservation.CommittedAt,

                ReleasedAt = reservation.ReleasedAt,

                CancelledAt = reservation.CancelledAt,

                ExpiredAt = reservation.ExpiredAt,

                IsDuplicateOperation = isDuplicate,

                RowVersion =
                    reservation.RowVersion?.ToArray()
            };
        }
    }
}
