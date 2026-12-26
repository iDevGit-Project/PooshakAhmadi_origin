#nullable enable
using Gbook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Application.Payments;
using PooshakAhmadi.Domain.Enums;
using Event = PooshakAhmadi.Domain.Enums.PaymentTransactionEventType;
using State = PooshakAhmadi.Domain.Enums.PaymentTransactionStatus;
using Result = PooshakAhmadi.Application.Payments.PaymentCallbackResult;

namespace PooshakAhmadi.Infrastructure.Payments;

public sealed partial class CheckoutPaymentService
{
    public async Task<Result> HandleCallbackAsync(string authority, string status, CancellationToken ct)
    {
        if (!gateway.IsSandbox || !gateway.CanReconcile || status is not ("OK" or "NOK") || string.IsNullOrWhiteSpace(authority))
            return Result.Invalid;

        var payment = await db.PaymentTransactions.Include(p => p.Order)
            .SingleOrDefaultAsync(p => p.Gateway == gateway.Name && p.IsSandbox == gateway.IsSandbox &&
                p.Authority == authority && p.IsActive, ct);
        // SQL Server can compare authorities case-insensitively.
        if (payment == null || payment.Authority != authority) return Result.Invalid;

        if (SandboxClosure.IsClosed(payment))
        {
            if (status != "OK" || payment.Order.CheckoutOperationId != payment.OperationId ||
                payment.Order.TotalAmount != payment.OrderAmount || payment.Amount != payment.OrderAmount * 10m ||
                payment.Currency != "IRR" || !ZarinPalGateway.IsAuthority(authority))
                return Result.Pending;

            var inquiry = await gateway.InquireAsync(authority, ct);
            if (inquiry.Outcome != GatewayOutcome.InquiryReceived || inquiry.Status is not ("PAID" or "VERIFIED"))
                return Result.Pending;

            payment.FinalizedAt = null;
            payment.Order.PaymentStatus = OrderPaymentStatus.RequiresReview;
            Record(payment, Event.Recovered, State.RequiresReview, PaymentActorType.Gateway, gatewayStatus: inquiry.Status);
            payment.NextInquiryAt = DateTime.UtcNow;
        }
        return await ProcessReturnAsync(payment, status, null, ct);
    }

    public async Task<Result> ReconcileAsync(int paymentId, int actorId, CancellationToken ct)
    {
        if (!gateway.IsSandbox || !gateway.CanReconcile) return Result.Invalid;
        var payment = await db.PaymentTransactions.Include(p => p.Order)
            .SingleOrDefaultAsync(p => p.Id == paymentId && p.Gateway == gateway.Name &&
                p.IsSandbox && p.IsActive, ct);
        if (payment == null || !CanResume(payment) || !ZarinPalGateway.IsAuthority(payment.Authority))
            return Result.Invalid;

        return await ProcessReturnAsync(payment, payment.CallbackStatus!, actorId, ct);
    }

    private static bool CanResume(PaymentTransaction payment) =>
        payment.Status is State.Redirected or State.RequiresReview &&
        payment.CallbackStatus is "NOK" or "OK" && payment.CallbackAt.HasValue &&
        !payment.FinalizedAt.HasValue && !payment.VerifiedAt.HasValue && payment.RefId == null &&
        payment.NextInquiryAt.HasValue;

    private async Task<Result> ProcessReturnAsync(PaymentTransaction payment, string status, int? actorId, CancellationToken ct)
    {
        var authority = payment.Authority!;
        var now = DateTime.UtcNow;
        var resume = CanResume(payment);
        if (resume && (actorId.HasValue || status == "NOK" || status == payment.CallbackStatus) && payment.NextInquiryAt > now)
            return Result.Pending;

        var recovering = payment.Status is State.Verifying or State.VerificationPending;
        if (!resume && payment.Status != State.Redirected &&
            !(recovering && payment.NextInquiryAt.HasValue && payment.NextInquiryAt <= now))
        {
            if (!await db.PaymentTransactionHistories.AnyAsync(h =>
                h.PaymentTransactionId == payment.Id && h.EventType == Event.DuplicateCallback, ct))
            {
                Record(payment, Event.DuplicateCallback, payment.Status);
                await db.SaveChangesAsync(ct);
            }
            // Resume a verified payment if the process stopped before local settlement.
            return payment.Status == State.Verified
                ? await SettleAsync(payment, State.Completed)
                : SettledResult(payment);
        }

        if (!actorId.HasValue)
        {
            payment.CallbackAt ??= now;
            payment.CallbackStatus = status;
            Record(payment, Event.CallbackReceived, State.VerificationPending, PaymentActorType.Gateway,
                gatewayStatus: status);
        }

        var expiredOrder = payment.Order.Status == OrderStatus.Expired &&
            payment.Order.PaymentStatus == OrderPaymentStatus.RequiresReview &&
            !payment.Order.IsPaid && !payment.Order.PaidAt.HasValue &&
            payment.Order.CheckoutOperationId == payment.OperationId &&
            payment.Order.TotalAmount == payment.OrderAmount && payment.Amount == payment.OrderAmount * 10m &&
            payment.Currency == "IRR" && payment.ExpiresAt <= now;
        if (!expiredOrder && !MatchesOrder(payment))
            return await ReviewAsync(payment);

        // RowVersion claims this attempt before any external call. Allow recovery after a lost response.
        payment.NextInquiryAt = now.AddMinutes(2);
        var inquireFirst = status == "NOK" || recovering || resume;
        if (inquireFirst)
            BeginInquiry(payment, actorId);
        else
            BeginVerification(payment);

        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return Result.Pending; }

        if (inquireFirst)
        {
            var state = await ReadInquiryAsync(payment, authority);
            if (state is "FAILED" or "REVERSED")
                return await FinishUnsuccessfulAsync(payment, state);
            if (state == "IN_BANK" && actorId.HasValue && !expiredOrder && payment.ExpiresAt <= now)
                return await SettleAsync(payment, State.Expired);
            if (state is not ("PAID" or "VERIFIED") || (status != "OK" && !actorId.HasValue))
                return await ReviewAsync(payment, retryable: true);

            BeginVerification(payment);
            await db.SaveChangesAsync();
        }

        var verification = await gateway.VerifyAsync(authority, payment.Amount, CancellationToken.None);
        payment.GatewayCode = verification.Code;
        Record(payment, Event.VerificationResult, State.Verifying, PaymentActorType.Gateway);
        if (verification.Code == -51)
        {
            // A failed attempt is terminal only if the independent inquiry confirms it.
            BeginInquiry(payment);
            await db.SaveChangesAsync();
            var inquiryStatus = await ReadInquiryAsync(payment, authority);
            payment.GatewayCode = verification.Code;
            if (inquiryStatus is "FAILED" or "REVERSED")
                return await FinishUnsuccessfulAsync(payment, inquiryStatus);
            return await ReviewAsync(payment, retryable: true);
        }
        if (verification.Outcome is not (GatewayOutcome.Verified or GatewayOutcome.AlreadyVerified) ||
            string.IsNullOrEmpty(verification.RefId))
            return await ReviewAsync(payment);

        if (verification.Outcome == GatewayOutcome.AlreadyVerified)
        {
            BeginInquiry(payment);
            await db.SaveChangesAsync();
            var state = await ReadInquiryAsync(payment, authority);
            payment.GatewayCode = verification.Code;
            if (state != "VERIFIED") return await ReviewAsync(payment);
        }

        if (await db.PaymentTransactions.AnyAsync(p => p.Id != payment.Id &&
            p.Gateway == payment.Gateway && p.IsSandbox == payment.IsSandbox && p.RefId == verification.RefId))
            return await ReviewAsync(payment);

        payment.RefId = verification.RefId;
        payment.VerifiedAt = DateTime.UtcNow;
        payment.Fee = verification.Fee ?? payment.Fee;
        payment.FeeType = verification.FeeType ?? payment.FeeType;
        payment.CardPan = verification.CardPan;
        payment.CardHash = verification.CardHash;
        payment.NextInquiryAt = null;

        // A late confirmation still represents money received. Never fulfill it automatically.
        await db.Entry(payment.Order).ReloadAsync();
        if (db.Entry(payment.Order).State == EntityState.Detached || !MatchesOrder(payment) ||
            payment.ExpiresAt <= DateTime.UtcNow)
            return await ReviewAsync(payment);

        Record(payment, Event.Verified, State.Verified);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.GetBaseException() is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
        {
            // The unique reference index won a race. Do not associate the receipt with two payments.
            db.ChangeTracker.Clear();
            var conflict = await db.PaymentTransactions.SingleAsync(p => p.Id == payment.Id);
            if (conflict.Status != State.Verifying) return Result.Pending;
            conflict.GatewayCode = verification.Code;
            return await ReviewAsync(conflict);
        }
        return await SettleAsync(payment, State.Completed);
    }

    private static bool MatchesOrder(PaymentTransaction p) =>
        p.Currency == "IRR" && p.Amount > 0 && p.Amount == p.OrderAmount * 10m &&
        p.Order.TotalAmount == p.OrderAmount && p.Order.CheckoutOperationId == p.OperationId &&
        p.Order.IsActive && !p.Order.IsPaid && p.Order.PaidAt == null &&
        p.Order.Status == OrderStatus.PendingPayment && p.Order.PaymentStatus == OrderPaymentStatus.Pending;

    private static void BeginVerification(PaymentTransaction payment)
    {
        payment.VerificationCount++;
        Record(payment, Event.VerificationRequested, State.Verifying);
    }

    private static void BeginInquiry(PaymentTransaction payment, int? actorId = null)
    {
        payment.InquiryCount++;
        payment.LastInquiryAt = DateTime.UtcNow;
        payment.NextInquiryAt = payment.LastInquiryAt.Value.AddMinutes(2);
        Record(payment, Event.InquiryRequested, payment.Status == State.Verifying ? State.Verifying : State.VerificationPending,
            actorId.HasValue ? PaymentActorType.Administrator : PaymentActorType.System, actorId);
    }

    private async Task<string?> ReadInquiryAsync(PaymentTransaction payment, string authority)
    {
        var inquiry = await gateway.InquireAsync(authority, CancellationToken.None);
        payment.GatewayCode = inquiry.Code;
        var state = inquiry.Outcome == GatewayOutcome.InquiryReceived ? inquiry.Status : null;
        Record(payment, Event.InquiryResult, payment.Status, PaymentActorType.Gateway, gatewayStatus: state);
        return state;
    }

    private async Task<Result> FinishUnsuccessfulAsync(PaymentTransaction payment, string state)
    {
        // NOK alone is not evidence of cancellation. Only a terminal inquiry permits release.
        var target = state == "REVERSED" ? State.Reversed :
            payment.CallbackStatus == "NOK" ? State.Cancelled : State.Failed;
        if (payment.Order.Status != OrderStatus.Expired)
            return await SettleAsync(payment, target);

        // The reservation was already released. Only the financial outcome is still open.
        payment.Order.PaymentStatus = target == State.Cancelled ? OrderPaymentStatus.Cancelled : OrderPaymentStatus.Failed;
        Record(payment, target == State.Reversed ? Event.Reversed :
            target == State.Cancelled ? Event.Cancelled : Event.Failed, target, PaymentActorType.Gateway);
        payment.FinalizedAt = DateTime.UtcNow;
        payment.NextInquiryAt = null;
        await db.SaveChangesAsync();
        return SettledResult(payment);
    }

    private async Task<Result> ReviewAsync(PaymentTransaction payment, bool retryable = false)
    {
        payment.NextInquiryAt = retryable ? DateTime.UtcNow.AddMinutes(1) : null;
        Record(payment, Event.ReviewRequired, State.RequiresReview);
        await db.SaveChangesAsync();
        return Result.Pending;
    }
}
