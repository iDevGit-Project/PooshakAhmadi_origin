#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Payments;

public interface ICheckoutPaymentService
{
    bool IsAvailable { get; }
    Task<PaymentCallbackResult> ReconcileAsync(int paymentId, int actorId, CancellationToken ct);
    Task<PaymentCallbackResult> HandleCallbackAsync(string authority, string status, CancellationToken ct);
    Task<CheckoutPaymentResult> StartAsync(Guid checkoutId, int? customerId, decimal confirmedTotal, CancellationToken ct);
}

public enum PaymentCallbackResult { Invalid, Pending, Unsuccessful, Verified, Cancelled }

public enum CheckoutPaymentState { Unavailable, NotPayable, PendingReview, Rejected, Redirect }
public sealed record CheckoutPaymentResult(CheckoutPaymentState State, Uri? RedirectUrl = null);
