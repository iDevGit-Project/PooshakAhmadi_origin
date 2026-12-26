#nullable enable
using System;
using System.Collections.Generic;
using PooshakAhmadi.Domain.Enums;

namespace Gbook.Domain.Entities;

public sealed class PaymentTransaction : BaseEntity
{
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public Guid OperationId { get; set; }
    public string Gateway { get; set; } = null!;
    public bool IsSandbox { get; set; }
    public string? Authority { get; set; }
    public string? RefId { get; set; }
    public PaymentTransactionStatus Status { get; set; }

    // Order total in toman. Amount and Fee are in rials.
    public decimal OrderAmount { get; set; }
    public long Amount { get; set; }
    public string Currency { get; set; } = null!;
    public long? Fee { get; set; }
    public string? FeeType { get; set; }
    // Masked PAN only.
    public string? CardPan { get; set; }
    public string? CardHash { get; set; }
    public int? GatewayCode { get; set; }
    public string? GatewayMessage { get; set; }
    public string? CallbackStatus { get; set; }

    public DateTime? RequestedAt { get; set; }
    public DateTime? CallbackAt { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public DateTime? FinalizedAt { get; set; }
    public DateTime? LastInquiryAt { get; set; }
    public DateTime? NextInquiryAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public int InquiryCount { get; set; }
    public int VerificationCount { get; set; }

    public ICollection<PaymentTransactionHistory> History { get; set; } = new List<PaymentTransactionHistory>();
}
