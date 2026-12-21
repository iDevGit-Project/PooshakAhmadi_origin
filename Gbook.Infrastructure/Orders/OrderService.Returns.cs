using Gbook.Domain.Context;
using Gbook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PooshakAhmadi.Application.Inventory.DTOs;
using PooshakAhmadi.Application.Orders.DTOs;
using PooshakAhmadi.Domain.Enums;
using PooshakAhmadi.Infrastructure.Inventory;

namespace PooshakAhmadi.Infrastructure.Orders;

public sealed partial class OrderService
{
    public Task<int> CreateOrderReturnAsync(CreateOrderReturnRequest request, int actorUserId, CancellationToken ct = default)
    {
        if (request.OrderId <= 0 || request.OperationId == Guid.Empty || !Enum.IsDefined(request.Reason) ||
            request.Note?.Trim().Length > 1000 || request.Quantities.Count == 0 ||
            request.Quantities.Any(item => item.Key <= 0 || item.Value <= 0))
            throw new ArgumentException("اطلاعات درخواست مرجوعی معتبر نیست.");

        return ExecuteStatusWriteAsync(async (db, token) =>
        {
            await RequireReturnActorAsync(db, actorUserId, token);
            var previous = await db.OrderReturns.AsNoTracking().Include(x => x.Items)
                .SingleOrDefaultAsync(x => x.OperationId == request.OperationId, token);
            if (previous != null)
            {
                if (previous.OrderId == request.OrderId && previous.RequestedByUserId == actorUserId &&
                    previous.Reason == request.Reason && previous.Note == request.Note?.Trim() &&
                    previous.Items.Count == request.Quantities.Count && previous.Items.All(x =>
                        request.Quantities.TryGetValue(x.OrderItemId, out var units) && units == x.Quantity))
                    return previous.Id;
                throw new InvalidOperationException("شناسهٔ این درخواست قبلاً استفاده شده است.");
            }

            var now = DateTime.UtcNow;
            var order = await db.Orders.AsNoTracking().Include(x => x.OrderItems)
                .SingleOrDefaultAsync(x => x.Id == request.OrderId && x.IsActive, token);
            if (order == null || order.Status != OrderStatus.Delivered || !order.IsPaid ||
                order.PaymentStatus != OrderPaymentStatus.Paid || !order.PaidAt.HasValue ||
                order.DeliveredAt is not DateTime delivered || delivered > now || delivered < now.AddDays(-OrderReturn.WindowDays))
                throw new InvalidOperationException("سفارش در مهلت مجاز مرجوعی یا وضعیت پرداخت‌شده و تحویل‌داده‌شده نیست.");

            var lines = order.OrderItems.ToDictionary(x => x.Id);
            var lineIds = request.Quantities.Keys.ToArray();
            var alreadyRequested = await db.OrderReturns.AsNoTracking()
                .Where(x => x.OrderId == order.Id && x.Status != OrderReturnStatus.Rejected)
                .SelectMany(x => x.Items).Where(x => lineIds.Contains(x.OrderItemId))
                .GroupBy(x => x.OrderItemId).Select(g => new { Id = g.Key, Quantity = g.Sum(x => (long)x.Quantity) })
                .ToDictionaryAsync(x => x.Id, x => x.Quantity, token);

            var entry = new OrderReturn
            {
                OrderId = order.Id, OperationId = request.OperationId, RequestedByUserId = actorUserId,
                Reason = request.Reason, Status = OrderReturnStatus.Pending, Note = request.Note?.Trim()
            };
            foreach (var (lineId, units) in request.Quantities)
            {
                if (!lines.TryGetValue(lineId, out var line) || units + alreadyRequested.GetValueOrDefault(lineId) > line.Quantity ||
                    line.Price < 0)
                    throw new InvalidOperationException("تعداد مرجوعی از تعداد باقی‌ماندهٔ خرید بیشتر است.");
                entry.Items.Add(new OrderReturnItem { OrderItemId = lineId, Quantity = units, UnitRefundAmount = line.Price });
            }

            entry.History.Add(new OrderReturnHistory { Status = entry.Status, ActorUserId = actorUserId });
            db.OrderReturns.Add(entry);
            await db.SaveChangesAsync(token);
            return entry.Id;
        }, ct);
    }

    public Task<int> ChangeOrderReturnAsync(ChangeOrderReturnRequest request, int actorUserId, CancellationToken ct = default)
    {
        if (request.OrderId <= 0 || request.ReturnId <= 0 || request.ExpectedRowVersion is not { Length: 8 } ||
            !Enum.IsDefined(request.Target) || request.Note?.Trim().Length > 1000 || request.RefundReference?.Trim().Length > 120)
            throw new ArgumentException("اطلاعات عملیات مرجوعی معتبر نیست.");

        return ExecuteStatusWriteAsync(async (db, token) =>
        {
            await RequireReturnActorAsync(db, actorUserId, token);
            var entry = await db.OrderReturns.Include(x => x.Items).ThenInclude(x => x.OrderItem).ThenInclude(x => x.Components)
                .SingleOrDefaultAsync(x => x.Id == request.ReturnId && x.OrderId == request.OrderId, token)
                ?? throw new InvalidOperationException("پروندهٔ مرجوعی پیدا نشد.");
            if (entry.RowVersion == null || !entry.RowVersion.SequenceEqual(request.ExpectedRowVersion))
                throw new DbUpdateConcurrencyException("پروندهٔ مرجوعی تغییر کرده است.");
            if (!entry.CanChangeTo(request.Target) ||
                (request.Target == OrderReturnStatus.Rejected && string.IsNullOrWhiteSpace(request.Note)))
                throw new InvalidOperationException("مرحلهٔ انتخابی یا علت رد مرجوعی معتبر نیست.");

            if (request.Target == OrderReturnStatus.Received)
            {
                if (request.WarehouseId is not > 0 || !request.Damaged.HasValue)
                    throw new InvalidOperationException("انبار مقصد و وضعیت کالا را مشخص کنید.");
                await ReceiveReturnItemsAsync(db, entry, request.WarehouseId.Value, request.Damaged.Value, actorUserId, token);
                entry.ReceivingWarehouseId = request.WarehouseId;
                entry.ReceivedDamaged = request.Damaged;
            }

            if (request.Target == OrderReturnStatus.RefundConfirmed)
            {
                if (string.IsNullOrWhiteSpace(request.RefundReference))
                    throw new InvalidOperationException("مرجع تأیید استرداد وجه الزامی است.");
                entry.RefundReference = request.RefundReference.Trim();
            }

            entry.History.Add(new OrderReturnHistory
            {
                PreviousStatus = entry.Status, Status = request.Target, ActorUserId = actorUserId, Note = request.Note?.Trim()
            });
            entry.Status = request.Target;
            await db.SaveChangesAsync(token);
            return entry.Id;
        }, ct);
    }

    private async Task ReceiveReturnItemsAsync(ApplicationDbContext db, OrderReturn entry, int warehouseId,
        bool damaged, int actorUserId, CancellationToken ct)
    {
        var warehouse = await db.Warehouses.AsNoTracking().SingleOrDefaultAsync(w => w.Id == warehouseId &&
            w.IsActive && w.AllowReturns && w.AllowStockIn && w.OperationalStatus == WarehouseOperationalStatus.Operational, ct);
        if (warehouse == null || (damaged && ((warehouse.WarehouseType is not WarehouseType.Returns and not WarehouseType.Damaged) ||
            warehouse.AllowOnlineSales || warehouse.AllowInStoreSales)))
            throw new InvalidOperationException("برای کالای معیوب انبار مرجوعی یا معیوب بدون امکان فروش انتخاب کنید.");

        var bySku = new Dictionary<int, int>();
        foreach (var returned in entry.Items)
        {
            var purchased = returned.OrderItem;
            if (purchased.SaleMode == SaleMode.Pack)
            {
                if (purchased.Components.Count == 0 || purchased.Quantity <= 0)
                    throw new InvalidOperationException("ترکیب پک سفارش برای ثبت دریافت کامل نیست.");
                foreach (var component in purchased.Components)
                {
                    if (component.Quantity <= 0 || component.Quantity % purchased.Quantity != 0)
                        throw new InvalidOperationException("ترکیب پک با تعداد خرید مطابقت ندارد.");
                    AddUnits(component.ProductVariantId, component.Quantity / purchased.Quantity * returned.Quantity);
                }
            }
            else if (purchased.ProductVariantId is int sku)
            {
                AddUnits(sku, returned.Quantity);
            }
            else
            {
                throw new InvalidOperationException("تنوع سفارش برای ثبت دریافت در دسترس نیست.");
            }
        }

        var skuIds = bySku.Keys.ToArray();
        var stocked = await db.WarehouseInventories.AsNoTracking().Where(i => i.WarehouseId == warehouseId &&
            i.IsActive && skuIds.Contains(i.ProductVariantId)).ToDictionaryAsync(i => i.ProductVariantId, ct);
        if (stocked.Count != bySku.Count || stocked.Values.Any(i => i.RowVersion is not { Length: 8 }))
            throw new InvalidOperationException("ابتدا اتصال همهٔ تنوع‌های مرجوعی به انبار مقصد را بررسی کنید.");

        var operations = bySku.Select(pair => new StockOperationRequest
        {
            WarehouseInventoryId = stocked[pair.Key].Id, Quantity = pair.Value,
            ExpectedRowVersion = stocked[pair.Key].RowVersion!, OperationId = Guid.NewGuid(),
            TransactionType = InventoryTransactionType.CustomerReturn, ReferenceType = InventoryReferenceType.ReturnOrder,
            ReferenceId = entry.Id
        }).ToArray();
        await using var scope = _scopeFactory.CreateAsyncScope();
        var inventory = scope.ServiceProvider.GetRequiredService<CentralInventoryService>();
        await inventory.ReceiveOrderReturnAsync(db, operations, actorUserId, ct);

        void AddUnits(int sku, int quantity)
        {
            var total = (long)bySku.GetValueOrDefault(sku) + quantity;
            if (quantity <= 0 || total > int.MaxValue) throw new InvalidOperationException("تعداد مرجوعی از محدودهٔ مجاز بیشتر است.");
            bySku[sku] = (int)total;
        }
    }

    private static async Task RequireReturnActorAsync(ApplicationDbContext db, int actorUserId, CancellationToken ct)
    {
        if (actorUserId <= 0 || !await db.Users.AnyAsync(user => user.Id == actorUserId && user.IsActive, ct))
            throw new UnauthorizedAccessException("کاربر انجام‌دهنده مجاز نیست.");
    }
}
