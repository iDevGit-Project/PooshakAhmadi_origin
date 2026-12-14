#nullable enable
using PooshakAhmadi.Domain.Enums;

namespace Gbook.Web.Areas.Administrator.Models;

public sealed record OrderHistoryEntry(OrderStatus? Previous, OrderStatus Current,
    DateTime ChangedAt, bool SystemGenerated, int? ActorId, string? Reason);

public sealed record OrderActivity(OrderStatus? Next, string? BlockedReason,
    IReadOnlyList<OrderHistoryEntry> History);
