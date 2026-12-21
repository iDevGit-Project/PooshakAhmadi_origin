using System;
using System.Collections.Generic;
using PooshakAhmadi.Domain.Enums;

namespace Gbook.Domain.Entities;

public sealed class OrderReturn : BaseEntity
{
    public const int WindowDays = 7;

    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public Guid OperationId { get; set; }
    public int RequestedByUserId { get; set; }
    public OrderReturnReason Reason { get; set; }
    public OrderReturnStatus Status { get; set; }
#nullable enable annotations
    public string? Note { get; set; }
#nullable restore annotations
    public int? ReceivingWarehouseId { get; set; }
    public bool? ReceivedDamaged { get; set; }
#nullable enable annotations
    public string? RefundReference { get; set; }
#nullable restore annotations
    public ICollection<OrderReturnItem> Items { get; set; } = new List<OrderReturnItem>();
    public ICollection<OrderReturnHistory> History { get; set; } = new List<OrderReturnHistory>();

    public bool CanChangeTo(OrderReturnStatus target) => Status switch
    {
        OrderReturnStatus.Pending => target is OrderReturnStatus.Approved or OrderReturnStatus.Rejected,
        OrderReturnStatus.Approved => target is OrderReturnStatus.Received or OrderReturnStatus.Rejected,
        OrderReturnStatus.Received => target == OrderReturnStatus.RefundConfirmed,
        OrderReturnStatus.RefundConfirmed => target == OrderReturnStatus.Closed,
        _ => false
    };
}

public sealed class OrderReturnItem : BaseEntity
{
    public int OrderReturnId { get; set; }
    public int OrderItemId { get; set; }
    public OrderItem OrderItem { get; set; } = null!;
    public int Quantity { get; set; }
    public decimal UnitRefundAmount { get; set; }
}

public sealed class OrderReturnHistory : BaseEntity
{
    public int OrderReturnId { get; set; }
    public OrderReturnStatus? PreviousStatus { get; set; }
    public OrderReturnStatus Status { get; set; }
    public int ActorUserId { get; set; }
#nullable enable annotations
    public string? Note { get; set; }
#nullable restore annotations
}
