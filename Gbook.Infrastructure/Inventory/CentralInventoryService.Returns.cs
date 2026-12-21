using Gbook.Domain.Context;
using PooshakAhmadi.Application.Inventory.DTOs;
using PooshakAhmadi.Domain.Enums;

namespace PooshakAhmadi.Infrastructure.Inventory;

public sealed partial class CentralInventoryService
{
    internal async Task ReceiveOrderReturnAsync(ApplicationDbContext db, IReadOnlyList<StockOperationRequest> requests,
        int actorUserId, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction == null || requests.Count == 0)
            throw new InvalidOperationException("ثبت ورود مرجوعی به تراکنش و اقلام معتبر نیاز دارد.");

        var actorName = await RequireManagerAsync(db, actorUserId, ct);
        var operationGroupId = Guid.NewGuid();
        var affectedVariants = new List<int>();
        foreach (var request in requests.OrderBy(x => x.WarehouseInventoryId))
        {
            ValidateRequest(request, StockOperationMode.Increase);
            var result = await ExecuteCoreAsync(db, request, StockOperationMode.Increase, operationGroupId,
                null, actorUserId, actorName, ct);
            if (!result.IsDuplicateOperation) affectedVariants.Add(result.ProductVariantId);
        }

        await ReevaluateSmartPricingAsync(db, affectedVariants, ct);
    }
}
