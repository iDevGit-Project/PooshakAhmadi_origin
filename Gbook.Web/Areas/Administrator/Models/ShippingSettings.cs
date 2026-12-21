using System.ComponentModel.DataAnnotations;
using PooshakAhmadi.Domain.Enums;

namespace Gbook.Web.Areas.Administrator.Models;

public sealed record ShippingMethodRow(int Id, string Name, int DisplayOrder, bool Active);
public sealed record ShippingRateRow(int Id, string Destination, decimal Amount, bool Active);
public sealed record ShippingSettingsView(IReadOnlyList<ShippingMethodRow> Methods, ShippingMethodInput Method,
    IReadOnlyList<ShippingRateRow> Rates, ShippingRateInput Rate);

public sealed class ShippingMethodInput
{
    public int Id { get; set; }
    public string? Version { get; set; }

    [Required, StringLength(120)]
    public string Name { get; set; } = "";

    [Range(0, int.MaxValue)]
    public int DisplayOrder { get; set; }
    public bool Active { get; set; }
}

public sealed class ShippingRateInput
{
    public int Id { get; set; }
    public int ShippingMethodId { get; set; }
    public string? Version { get; set; }
    public ShippingRateScope Scope { get; set; }

    [StringLength(2)]
    public string? ProvinceCode { get; set; }

    [StringLength(4)]
    public string? CityCode { get; set; }

    [Required, StringLength(16)]
    public string Amount { get; set; } = "";

    public bool Active { get; set; }
}

internal sealed record ShippingGeography(IReadOnlyList<ShippingProvince> Provinces);
internal sealed record ShippingProvince(string Code, string Name, IReadOnlyList<ShippingCity> Cities);
internal sealed record ShippingCity(string Code, string Name, string Label);
