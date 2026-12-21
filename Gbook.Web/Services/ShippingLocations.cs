using System.Text.Json;
using Gbook.Web.Areas.Administrator.Models;

namespace Gbook.Web.Services;

internal static class ShippingLocations
{
    internal const string Asset = "data/iran-administrative-divisions-1404.json";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    internal static (ShippingProvince Province, ShippingCity City)? Find(
#nullable enable annotations
        ShippingGeography geography, string? key)
#nullable restore annotations
    {
        if (key is not { Length: > 0 and <= 7 }) return null;
        var codes = key.Split(':');
        if (codes.Length != 2) return null;
        var province = geography.Provinces.SingleOrDefault(p => p.Code == codes[0]);
        var city = province?.Cities.SingleOrDefault(c => c.Code == codes[1]);
        return province != null && city != null ? (province, city) : null;
    }

    internal static async Task<ShippingGeography> ReadAsync(IWebHostEnvironment environment, CancellationToken ct)
    {
        using var stream = environment.WebRootFileProvider.GetFileInfo(Asset).CreateReadStream();
        return await JsonSerializer.DeserializeAsync<ShippingGeography>(stream, JsonOptions, ct)
            ?? throw new InvalidOperationException("فهرست تقسیمات کشوری بارگذاری نشد.");
    }
}
