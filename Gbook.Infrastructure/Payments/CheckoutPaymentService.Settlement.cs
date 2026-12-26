#nullable enable
using System.Data;
using Gbook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Domain.Entities;
using PooshakAhmadi.Domain.Enums;
using PooshakAhmadi.Infrastructure.Orders;
using Event = PooshakAhmadi.Domain.Enums.PaymentTransactionEventType;
using State = PooshakAhmadi.Domain.Enums.PaymentTransactionStatus;
using Result = PooshakAhmadi.Application.Payments.PaymentCallbackResult;

namespace PooshakAhmadi.Infrastructure.Payments;

public sealed partial class CheckoutPaymentService
{
    private async Task<Result> SettleAsync(PaymentTransaction payment, State target)
    {
        var version = payment.RowVersion;
        try
        {
            // The gateway call has finished. All inventory saves participate in this transaction.
            await using var scope = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var current = await db.PaymentTransactions.AsNoTracking()
                .SingleAsync(p => p.Id == payment.Id);
            if (current.FinalizedAt.HasValue || version == null || current.RowVersion == null ||
                !version.SequenceEqual(current.RowVersion))
                return SettledResult(current);

            var paid = target == State.Completed;
            var expired = target == State.Expired;
            var cancelled = target == State.Cancelled;
            var order = await db.Orders.Include(o => o.OrderItems).ThenInclude(i => i.Components)
                .AsSingleQuery().SingleAsync(o => o.Id == payment.OrderId);
            // The callback may have loaded this order before making a network request.
            await db.Entry(order).ReloadAsync();
            if (!MatchesOrder(payment) || order.ReservationGroupId is not Guid group ||
                !await OrderService.ValidatePersistedReservationsAsync(db, order, CancellationToken.None,
                    allowExpiredRelease: !paid))
                throw new InvalidOperationException("مغایرت سفارش یا رزرو در زمان نهایی‌سازی پرداخت.");

            if (expired && (current.Status != State.VerificationPending || current.ExpiresAt > DateTime.UtcNow ||
                await db.InventoryReservations.AnyAsync(r => r.ReservationGroupId == group &&
                    r.ExpiresAt > DateTime.UtcNow)))
                throw new InvalidOperationException("مهلت تمام اقلام رزرو هنوز پایان نیافته است.");

            if (paid && (current.Status != State.Verified || !current.VerifiedAt.HasValue ||
                string.IsNullOrWhiteSpace(current.RefId) || current.ExpiresAt <= DateTime.UtcNow))
                throw new InvalidOperationException("پرداخت تأییدشده با رزرو معتبر یافت نشد.");

            if (!paid && (current.VerifiedAt.HasValue || current.RefId != null ||
                current.Status is not (State.Requesting or State.Verifying or State.VerificationPending)))
                throw new InvalidOperationException("آزادسازی رزرو برای این پرداخت مجاز نیست.");

            var results = await inventory.CompleteGroupInTransactionAsync(db, group, payment.OperationId,
                paid ? InventoryReservationStatus.Committed : InventoryReservationStatus.Released,
                CancellationToken.None);
            if (results.Any(r => r.IsDuplicateOperation))
                throw new InvalidOperationException("گردش قبلی انبار نیاز به بررسی دارد.");

            var now = DateTime.UtcNow;
            var reason = expired ? "پایان مهلت رزرو با پاسخ IN_BANK و ارجاع پرداخت به بررسی" :
                paid ? "تأیید پرداخت و قطعی‌شدن موجودی سفارش" :
                cancelled ? "لغو سفارش پس از بازگشت ناموفق و تأیید عدم پرداخت" :
                target == State.Reversed ? "برگشت تراکنش و آزادسازی رزرو" : "پرداخت ناموفق و آزادسازی رزرو";

            order.Status = expired ? OrderStatus.Expired :
                paid ? OrderStatus.Paid : cancelled ? OrderStatus.Cancelled : OrderStatus.PaymentFailed;
            order.PaymentStatus = expired ? OrderPaymentStatus.RequiresReview : paid ? OrderPaymentStatus.Paid :
                cancelled ? OrderPaymentStatus.Cancelled : OrderPaymentStatus.Failed;
            order.IsPaid = paid;
            order.PaidAt = paid ? current.VerifiedAt : null;
            if (cancelled)
            {
                order.CancelledAt = now;
                order.CancellationReason = reason;
            }
            order.StatusHistories.Add(new OrderStatusHistory
            {
                PreviousStatus = OrderStatus.PendingPayment, NewStatus = order.Status,
                ChangedAt = now, IsSystemGenerated = true, Reason = reason
            });

            Record(payment, paid ? Event.StockCommitted : Event.StockReleased, payment.Status);
            if (expired)
            {
                Record(payment, Event.Expired, State.Expired);
                Record(payment, Event.ReviewRequired, State.RequiresReview);
                payment.NextInquiryAt = now.AddMinutes(1);
                await db.SaveChangesAsync();
                await scope.CommitAsync();
                return Result.Pending;
            }

            Record(payment, target switch
            {
                State.Completed => Event.Completed,
                State.Cancelled => Event.Cancelled,
                State.Reversed => Event.Reversed,
                _ => Event.Failed
            }, target);
            payment.FinalizedAt = now;
            payment.NextInquiryAt = null;
            await db.SaveChangesAsync();
            await scope.CommitAsync();
            return SettledResult(payment);
        }
        catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException or DbUpdateException ||
            ex.GetBaseException() is Microsoft.Data.SqlClient.SqlException { Number: 1205 })
        {
            // The transaction was rolled back, including any intermediate ledger saves.
            db.ChangeTracker.Clear();
            var persisted = await db.PaymentTransactions.SingleAsync(p => p.Id == payment.Id);
            if (persisted.FinalizedAt.HasValue || version == null || persisted.RowVersion == null ||
                !version.SequenceEqual(persisted.RowVersion))
                return SettledResult(persisted);

            persisted.GatewayCode = payment.GatewayCode;
            persisted.CallbackStatus = payment.CallbackStatus;
            return await ReviewAsync(persisted);
        }
    }

    private static Result SettledResult(PaymentTransaction payment) =>
        !payment.FinalizedAt.HasValue ? Result.Pending : payment.Status switch
        {
            State.Completed => Result.Verified,
            State.Cancelled => Result.Cancelled,
            State.Reversed or State.Failed => Result.Unsuccessful,
            _ => Result.Pending
        };
}
