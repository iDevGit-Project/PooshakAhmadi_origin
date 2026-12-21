using Gbook.Domain.Entities;
using PooshakAhmadi.Application.Orders.DTOs;
using PooshakAhmadi.Domain.Enums;

namespace Gbook.Web.Areas.Administrator.Models;

public sealed class OrderReturnInput
{
    public Guid OperationId { get; set; }
    public OrderReturnReason? Reason { get; set; }
#nullable enable annotations
    public string? Note { get; set; }
#nullable restore annotations
    public List<OrderReturnQuantity> Items { get; set; } = [];
}

public sealed class OrderReturnQuantity
{
    public int OrderItemId { get; set; }
    public int Quantity { get; set; }
}

public sealed record ReturnableOrder(int Id, string Number, DateTime DeliveredAt);
public sealed record OrderReturnsView(IReadOnlyList<ReturnableOrder> Orders, int Page, bool HasNext,
#nullable enable annotations
    OrderResult? Order, DateTime? DeliveredAt, bool CanPreview, OrderReturnInput Input, decimal? ItemSubtotal)
#nullable restore annotations
{
    public IReadOnlyList<OrderReturn> Cases { get; init; } = [];
    public IReadOnlyList<ReturnWarehouse> Warehouses { get; init; } = [];
    public IReadOnlyDictionary<int, long> ReturnedQuantities { get; init; } = new Dictionary<int, long>();
    public int CasePage { get; init; } = 1;
    public bool HasMoreCases { get; init; }
}

public sealed record ReturnWarehouse(int Id, string Title, bool CanReceive);

public sealed class OrderReturnChangeInput
{
    public int ReturnId { get; set; }
#nullable enable annotations
    public string? Version { get; set; }
#nullable restore annotations
    public OrderReturnStatus Target { get; set; }
#nullable enable annotations
    public string? Note { get; set; }
#nullable restore annotations
    public int? WarehouseId { get; set; }
    public bool? Damaged { get; set; }
#nullable enable annotations
    public string? RefundReference { get; set; }
#nullable restore annotations
    public bool RefundConfirmed { get; set; }
}
