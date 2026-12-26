#nullable enable
using System;
using PooshakAhmadi.Domain.Enums;

namespace Gbook.Domain.Entities;

public sealed class PaymentTransactionHistory : BaseEntity
{
    public int PaymentTransactionId { get; set; }
    public PaymentTransaction PaymentTransaction { get; set; } = null!;
    public Guid EventId { get; set; }
    public PaymentTransactionEventType EventType { get; set; }
    public PaymentTransactionStatus? PreviousStatus { get; set; }
    public PaymentTransactionStatus NewStatus { get; set; }
    public int? ActorUserId { get; set; }
    public ApplicationUser? ActorUser { get; set; }
    public PaymentActorType ActorType { get; set; }
    public int? GatewayCode { get; set; }
    public string? GatewayStatus { get; set; }
    public string? Description { get; set; }
}
