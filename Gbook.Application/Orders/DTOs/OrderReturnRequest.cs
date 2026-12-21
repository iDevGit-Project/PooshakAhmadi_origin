#nullable enable annotations
using PooshakAhmadi.Domain.Enums;

namespace PooshakAhmadi.Application.Orders.DTOs;

public sealed record CreateOrderReturnRequest(int OrderId, Guid OperationId, OrderReturnReason Reason, string? Note,
    IReadOnlyDictionary<int, int> Quantities);

public sealed record ChangeOrderReturnRequest(int OrderId, int ReturnId, byte[] ExpectedRowVersion,
    OrderReturnStatus Target, string? Note, int? WarehouseId, bool? Damaged, string? RefundReference);
