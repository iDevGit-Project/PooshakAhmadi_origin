#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PooshakAhmadi.Application.Payments;

public interface IPaymentGateway
{
    string Name { get; }
    bool IsSandbox { get; }
    bool CanRequest { get; }
    bool CanReconcile { get; }
    Task<GatewayResult> RequestAsync(long amountRial, string description, CancellationToken ct = default);
    Task<GatewayResult> VerifyAsync(string authority, long amountRial, CancellationToken ct = default);
    Task<GatewayResult> InquireAsync(string authority, CancellationToken ct = default);
}

public enum GatewayOutcome
{
    Uncertain,
    NotConfigured,
    Rejected,
    RedirectReady,
    Verified,
    AlreadyVerified,
    InquiryReceived
}

public sealed record GatewayResult(
    GatewayOutcome Outcome,
    int? Code = null,
    string? Authority = null,
    Uri? RedirectUrl = null,
    string? RefId = null,
    string? Status = null,
    long? Fee = null,
    string? FeeType = null,
    string? CardPan = null,
    string? CardHash = null);
