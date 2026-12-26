#nullable enable
using System.Data;
using Gbook.Domain.Context;
using Gbook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Application.Payments;
using PooshakAhmadi.Domain.Enums;
using PooshakAhmadi.Infrastructure.Orders;
using PooshakAhmadi.Infrastructure.Inventory;
using Event = PooshakAhmadi.Domain.Enums.PaymentTransactionEventType;
using State = PooshakAhmadi.Domain.Enums.PaymentTransactionStatus;

namespace PooshakAhmadi.Infrastructure.Payments;

public sealed partial class CheckoutPaymentService(ApplicationDbContext db, IPaymentGateway gateway,
    CentralInventoryService inventory) : ICheckoutPaymentService
{
    public bool IsAvailable => gateway.IsSandbox && gateway.CanRequest;

    public async Task<CheckoutPaymentResult> StartAsync(Guid checkoutId, int? customerId, decimal confirmedTotal, CancellationToken ct)
    {
        if (!IsAvailable) return new(CheckoutPaymentState.Unavailable);

        PaymentTransaction payment;
        try
        {
            await using var scope = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var order = await PayableOrderAsync(checkoutId, customerId, confirmedTotal, ct);
            if (order == null) return new(CheckoutPaymentState.NotPayable);

            // One gateway request per checkout. Retrying after failure requires a new reservation workflow.
            if (await db.PaymentTransactions.AnyAsync(p => p.OrderId == order.Id, ct))
                return new(CheckoutPaymentState.PendingReview);

            var rial = order.TotalAmount * 10m;
            if (rial <= 0 || rial > long.MaxValue || decimal.Truncate(rial) != rial)
                return new(CheckoutPaymentState.NotPayable);

            var expiry = await db.InventoryReservations.Where(r => r.ReservationGroupId == order.ReservationGroupId)
                .MinAsync(r => r.ExpiresAt, ct);
            if (expiry <= DateTime.UtcNow) return new(CheckoutPaymentState.NotPayable);

            payment = new PaymentTransaction
            {
                OrderId = order.Id, OperationId = checkoutId, OrderAmount = order.TotalAmount,
                Amount = (long)rial, Currency = "IRR", Gateway = gateway.Name, IsSandbox = gateway.IsSandbox,
                ExpiresAt = expiry, Status = State.Created
            };
            Record(payment, Event.Created, State.Created, PaymentActorType.Customer, order.UserId);
            Record(payment, Event.RequestSent, State.Requesting);
            db.PaymentTransactions.Add(payment);
            await db.SaveChangesAsync(ct);
            await scope.CommitAsync(ct);
        }
        catch (Exception ex) when (ex.GetBaseException() is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 or 1205 })
        {
            return new(CheckoutPaymentState.PendingReview);
        }

        // Once persisted, finish the bounded gateway call even if the browser disconnects.
        var result = await gateway.RequestAsync(payment.Amount, $"پرداخت سفارش {payment.OrderId}", CancellationToken.None);
        payment.GatewayCode = result.Code;
        payment.RequestedAt = payment.CreatedAt;
        payment.Fee = result.Fee;
        payment.FeeType = result.FeeType;

        if (result.Outcome == GatewayOutcome.Rejected)
        {
            var settled = await SettleAsync(payment, State.Failed);
            return new(settled == PaymentCallbackResult.Unsuccessful
                ? CheckoutPaymentState.Rejected : CheckoutPaymentState.PendingReview);
        }

        await using var finalize = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var outcome = new CheckoutPaymentResult(CheckoutPaymentState.PendingReview);
        if (result.Outcome == GatewayOutcome.RedirectReady && result.Authority != null && result.RedirectUrl != null)
        {
            payment.Authority = result.Authority;
            Record(payment, Event.AuthorityIssued, State.Requesting, PaymentActorType.Gateway);
            var current = await PayableOrderAsync(checkoutId, customerId, confirmedTotal, CancellationToken.None);
            if (current?.Id == payment.OrderId && payment.ExpiresAt > DateTime.UtcNow)
            {
                Record(payment, Event.Redirected, State.Redirected);
                outcome = new(CheckoutPaymentState.Redirect, result.RedirectUrl);
            }
            else Record(payment, Event.ReviewRequired, State.RequiresReview);
        }
        else Record(payment, Event.ReviewRequired, State.RequiresReview);

        await db.SaveChangesAsync();
        await finalize.CommitAsync();
        return outcome;
    }

    private async Task<Order?> PayableOrderAsync(Guid checkoutId, int? customerId, decimal total, CancellationToken ct)
    {
        var order = await db.Orders.AsNoTracking().AsSingleQuery()
            .Include(o => o.OrderItems).ThenInclude(i => i.Components)
            .SingleOrDefaultAsync(o => o.CheckoutOperationId == checkoutId && o.CustomerId == customerId &&
                o.IsActive && !o.IsPaid && o.PaidAt == null && o.TotalAmount == total &&
                o.Status == OrderStatus.PendingPayment && o.PaymentStatus == OrderPaymentStatus.Pending, ct);
        return order != null && await OrderService.ValidatePersistedReservationsAsync(db, order, ct) ? order : null;
    }

    private static void Record(PaymentTransaction payment, Event type, State next,
        PaymentActorType actor = PaymentActorType.System, int? userId = null, string? gatewayStatus = null)
    {
        payment.History.Add(new PaymentTransactionHistory
        {
            EventId = Guid.NewGuid(), EventType = type, ActorType = actor, ActorUserId = userId,
            PreviousStatus = type == Event.Created ? null : payment.Status, NewStatus = next,
            GatewayCode = payment.GatewayCode, GatewayStatus = gatewayStatus
        });
        payment.Status = next;
    }
}
