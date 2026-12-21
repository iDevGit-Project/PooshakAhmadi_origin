using PooshakAhmadi.Domain.Enums;

namespace Gbook.Domain.Entities;

public sealed class ShippingRate : BaseEntity
{
    public int ShippingMethodId { get; set; }
    public ShippingMethod ShippingMethod { get; set; } = null!;
    public ShippingRateScope Scope { get; set; }
#nullable enable annotations
    public string? ProvinceCode { get; set; }
    public string? CityCode { get; set; }
#nullable restore annotations
    public decimal Amount { get; set; }
}
