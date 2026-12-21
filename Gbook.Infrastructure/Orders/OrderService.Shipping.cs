using Gbook.Domain.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PooshakAhmadi.Application.Orders.DTOs;
using PooshakAhmadi.Domain.Enums;

namespace PooshakAhmadi.Infrastructure.Orders;

public sealed partial class OrderService
{
    public async Task<IReadOnlyList<ShippingQuote>> GetShippingQuotesAsync(
        ShippingDestination destination, CancellationToken cancellationToken = default)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await ReadShippingQuotesAsync(db, destination, cancellationToken);
    }

    private static async Task<IReadOnlyList<ShippingQuote>> ReadShippingQuotesAsync(
        ApplicationDbContext db, ShippingDestination destination, CancellationToken ct)
    {
        var rates = await db.ShippingRates.AsNoTracking().Where(rate =>
                rate.IsActive && rate.ShippingMethod.IsActive &&
                (rate.Scope == ShippingRateScope.Country ||
                 (rate.ProvinceCode == destination.ProvinceCode &&
                  (rate.Scope == ShippingRateScope.Province ||
                   (rate.Scope == ShippingRateScope.City && rate.CityCode == destination.CityCode)))))
            .OrderBy(rate => rate.ShippingMethod.DisplayOrder)
            .ThenBy(rate => rate.ShippingMethodId)
            .ThenByDescending(rate => rate.Scope)
            .Select(rate => new ShippingQuote(rate.ShippingMethodId, rate.Id, rate.ShippingMethod.Name, rate.Amount))
            .ToListAsync(ct);

        // The ordering keeps the most specific active rate for each method.
        return rates.DistinctBy(rate => rate.MethodId).ToArray();
    }
}
