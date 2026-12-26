#nullable enable
using Gbook.Domain.Context;
using Gbook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Domain.Entities;
using PooshakAhmadi.Domain.Enums;
using State = PooshakAhmadi.Domain.Enums.PaymentTransactionStatus;
using Event = PooshakAhmadi.Domain.Enums.PaymentTransactionEventType;

namespace PooshakAhmadi.Infrastructure.Payments;

public static class SandboxClosure
{
    public const string Title = "پایان آزمون Sandbox با وضعیت نامشخص";

    public static bool IsClosed(PaymentTransaction p) =>
        p.IsSandbox && p.Status == State.Expired && p.FinalizedAt.HasValue &&
        p.VerifiedAt == null && p.RefId == null && p.Order.Status == OrderStatus.Expired &&
        p.Order.PaymentStatus == OrderPaymentStatus.Cancelled && !p.Order.IsPaid && p.Order.PaidAt == null;

    public static bool CanClose(PaymentTransaction p) =>
        p.IsActive && p.IsSandbox && p.Gateway == ZarinPalGateway.GatewayName &&
        p.Status == State.RequiresReview && p.FinalizedAt == null && p.VerifiedAt == null && p.RefId == null &&
        p.Order.IsActive && p.Order.Status == OrderStatus.Expired && p.Order.PaymentStatus == OrderPaymentStatus.RequiresReview &&
        !p.Order.IsPaid && p.Order.PaidAt == null && p.Order.ReservationGroupId.HasValue &&
        p.ExpiresAt <= DateTime.UtcNow && p.History.Where(h => h.EventType == Event.InquiryResult)
            .OrderByDescending(h => h.Id).FirstOrDefault()?.GatewayStatus == "IN_BANK";

    public static async Task<bool> CloseAsync(ApplicationDbContext db, int id, int actorId, string version,
        string reason, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 500) return false;
        await using var scope = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var p = await db.PaymentTransactions.Include(t => t.Order).Include(t => t.History)
            .SingleOrDefaultAsync(t => t.Id == id, ct);
        if (p == null || p.RowVersion == null || Convert.ToBase64String(p.RowVersion) != version || !CanClose(p))
            return false;

        var reservations = await db.InventoryReservations.Where(r => r.ReservationGroupId == p.Order.ReservationGroupId)
            .Select(r => r.Status).ToListAsync(ct);
        if (reservations.Count == 0 || reservations.Any(s => s != InventoryReservationStatus.Released))
            return false;

        var now = DateTime.UtcNow;
        p.Status = State.Expired;
        p.FinalizedAt = now;
        p.NextInquiryAt = null;
        p.Order.PaymentStatus = OrderPaymentStatus.Cancelled;
        p.History.Add(new PaymentTransactionHistory
        {
            EventId = Guid.NewGuid(), EventType = Event.Expired, PreviousStatus = State.RequiresReview,
            NewStatus = State.Expired, ActorType = PaymentActorType.Administrator, ActorUserId = actorId,
            Description = Title + " — " + reason.Trim()
        });
        p.Order.StatusHistories.Add(new OrderStatusHistory
        {
            PreviousStatus = OrderStatus.Expired, NewStatus = OrderStatus.Expired, ChangedAt = now,
            ChangedByUserId = actorId, Reason = Title + "؛ پرداخت آزمایشی لغو شد."
        });
        await db.SaveChangesAsync(ct);
        await scope.CommitAsync(ct);
        return true;
    }
}
