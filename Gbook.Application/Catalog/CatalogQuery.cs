using Gbook.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Application.Pricing;
using PooshakAhmadi.Application.ShoppingCart;
using PooshakAhmadi.Domain.Entities;
using PooshakAhmadi.Domain.Enums;

namespace PooshakAhmadi.Application.Catalog;

public record CatalogOption(int Id, string Title);
public record CatalogFilter(int? Category, int? Brand, int? Color, int? Size, int Page = 1);
public record CatalogSku(int Id, string Code, string Color, string Size, decimal ListPrice, decimal? Price,
    decimal? WholesalePrice, long Available);
public record CatalogPack(int Id, string Title, decimal Price, long Available, IReadOnlyList<string> Components);
public record CatalogItem(int Id, string Title, string Brand, string Category, string Image,
    string Description, IReadOnlyList<CatalogSku> Choices, IReadOnlyList<CatalogPack> Packs, int? WholesaleMinimum);
public record CatalogPage(CatalogFilter Filter, IReadOnlyList<CatalogItem> Items, bool HasNext,
    List<CatalogOption> Categories, List<CatalogOption> Brands, List<CatalogOption> Colors, List<CatalogOption> Sizes);

public static class CatalogQuery
{
    public const int PageSize = 12;

    private static IQueryable<ProductVariant> Eligible(IGenericRepository<ProductVariant> source) =>
        source.GetQueryable().AsNoTracking().Where(v =>
            v.IsActive && !v.IsDeleted && v.SKU.Trim() != "" && v.Price > 0 &&
            v.Product.IsActive && !v.Product.IsDeleted && !v.Product.IsDigital &&
            v.Product.Brand.IsActive && !v.Product.Brand.IsDeleted &&
            v.Product.Category.IsActive && !v.Product.Category.IsDeleted &&
            v.WarehouseInventories.Any(i => i.IsActive && !i.IsDeleted && i.Stock > i.ReservedStock &&
                i.AllowOnlineSales && i.AllowReservation && i.Warehouse.IsActive && !i.Warehouse.IsDeleted &&
                i.Warehouse.OperationalStatus == WarehouseOperationalStatus.Operational &&
                i.Warehouse.AllowOnlineSales && i.Warehouse.AllowStockOut && i.Warehouse.AllowReservation) &&
            v.VariantAttributeValues.Count(a => a.IsActive && !a.IsDeleted &&
                a.ProductAttribute.Code == "color") == 1 &&
            v.VariantAttributeValues.Count(a => a.IsActive && !a.IsDeleted &&
                a.ProductAttribute.Code == "size") == 1 &&
            !v.VariantAttributeValues.Any(a => a.IsActive && !a.IsDeleted &&
                (!a.ProductAttribute.IsActive || a.ProductAttribute.IsDeleted ||
                 ((a.ProductAttribute.Code == "color" || a.ProductAttribute.Code == "size") &&
                  (!a.ProductAttribute.IsVariantAttribute || a.ProductAttributeValue.Title.Trim() == "")) ||
                 !a.ProductAttributeValue.IsActive || a.ProductAttributeValue.IsDeleted ||
                 a.ProductAttributeValue.ProductAttributeId != a.ProductAttributeId)));

    public static async Task<CatalogPage> ListAsync(IGenericRepository<ProductVariant> source,
        IGenericRepository<ProductSalePack> packs, IInventoryBasedPricingEngine pricing,
        CatalogFilter filter, bool wholesaleApproved, CancellationToken ct)
    {
        var all = Eligible(source);
        var categories = await all.Select(v => new CatalogOption(v.Product.CategoryId, v.Product.Category.Title))
            .Distinct().ToListAsync(ct);
        var brands = await all.Select(v => new CatalogOption(v.Product.BrandId, v.Product.Brand.Title))
            .Distinct().ToListAsync(ct);
        var attributes = await all.SelectMany(v => v.VariantAttributeValues)
            .Where(a => a.IsActive && !a.IsDeleted && a.ProductAttribute.IsFilterable &&
                (a.ProductAttribute.Code == "color" || a.ProductAttribute.Code == "size"))
            .Select(a => new { a.ProductAttribute.Code, a.ProductAttributeValueId, a.ProductAttributeValue.Title })
            .Distinct().OrderBy(a => a.Title).ToListAsync(ct);
        List<CatalogOption> Options(string code) => attributes
            .Where(a => string.Equals(a.Code, code, StringComparison.OrdinalIgnoreCase))
            .Select(a => new CatalogOption(a.ProductAttributeValueId, a.Title)).ToList();

        var query = all;
        if (filter.Category is int category) query = query.Where(v => v.Product.CategoryId == category);
        if (filter.Brand is int brand) query = query.Where(v => v.Product.BrandId == brand);
        if (filter.Color is int color) query = query.Where(v => v.VariantAttributeValues.Any(a =>
            a.IsActive && !a.IsDeleted && a.ProductAttribute.Code == "color" && a.ProductAttributeValueId == color));
        if (filter.Size is int size) query = query.Where(v => v.VariantAttributeValues.Any(a =>
            a.IsActive && !a.IsDeleted && a.ProductAttribute.Code == "size" && a.ProductAttributeValueId == size));

        var ids = await query.Select(v => new { v.ProductId, v.Product.DisplayOrder }).Distinct()
            .OrderBy(x => x.DisplayOrder).ThenByDescending(x => x.ProductId)
            .Skip((filter.Page - 1) * PageSize).Take(PageSize + 1).Select(x => x.ProductId).ToListAsync(ct);
        var selected = ids.Take(PageSize).ToArray();
        var matching = await query.Where(v => selected.Contains(v.ProductId)).Select(v => v.Id).ToListAsync(ct);
        var items = await ReadAsync(all.Where(v => selected.Contains(v.ProductId)), packs, pricing,
            wholesaleApproved, matching.ToHashSet(), ct);
        return new(filter, items, ids.Count > PageSize, categories, brands, Options("color"), Options("size"));
    }

    public static async Task<CatalogItem> DetailsAsync(IGenericRepository<ProductVariant> source,
        IGenericRepository<ProductSalePack> packs, IInventoryBasedPricingEngine pricing,
        int id, bool wholesaleApproved, CancellationToken ct) =>
        (await ReadAsync(Eligible(source).Where(v => v.ProductId == id), packs, pricing,
            wholesaleApproved, null, ct)).SingleOrDefault();

    private static async Task<List<CatalogItem>> ReadAsync(IQueryable<ProductVariant> query,
        IGenericRepository<ProductSalePack> packSource, IInventoryBasedPricingEngine pricing,
        bool wholesaleApproved, HashSet<int> matching, CancellationToken ct)
    {
        var rows = await query.OrderBy(v => v.Product.DisplayOrder).ThenByDescending(v => v.ProductId)
            .ThenByDescending(v => v.IsDefault).ThenBy(v => v.DisplayOrder).ThenBy(v => v.Id)
            .Select(v => new {
                v.ProductId, v.Product.Title, Brand = v.Product.Brand.Title, Category = v.Product.Category.Title,
                v.Product.ImageUrl, v.Product.ShortDescription, v.Id, v.SKU,
                v.Product.RetailSaleEnabled, v.Product.WholesaleMinimumQuantity, v.WholesaleUnitPrice,
                Color = v.VariantAttributeValues.Where(a => a.IsActive && !a.IsDeleted &&
                    a.ProductAttribute.Code == "color").Select(a => a.ProductAttributeValue.Title).FirstOrDefault(),
                Size = v.VariantAttributeValues.Where(a => a.IsActive && !a.IsDeleted &&
                    a.ProductAttribute.Code == "size").Select(a => a.ProductAttributeValue.Title).FirstOrDefault()
            }).ToListAsync(ct);
        var productIds = rows.Select(row => row.ProductId).Distinct().ToArray();
        var packGroups = await packSource.GetQueryable().AsNoTracking().Include(p => p.Components)
            .Where(p => p.IsActive && productIds.Contains(p.ProductId)).OrderBy(p => p.Id).ToListAsync(ct);
        var packsByProduct = packGroups.ToLookup(p => p.ProductId);
        var result = new List<CatalogItem>();
        foreach (var group in rows.GroupBy(v => v.ProductId))
        {
            var prices = (await pricing.PreviewOnlineAsync(group.Key, ct))
                .Where(p => p.Scope == PriceScope.Global && p.AvailableStock > 0)
                .ToDictionary(p => p.ProductVariantId);
            var variants = group.Where(v => prices.ContainsKey(v.Id)).ToDictionary(v => v.Id);
            var skus = variants.Values.ToDictionary(v => v.Id, v => new SaleSku(v.ProductId, true,
                v.RetailSaleEnabled, v.WholesaleMinimumQuantity, wholesaleApproved ? v.WholesaleUnitPrice : null, prices[v.Id]));
            var definitions = packsByProduct[group.Key].ToDictionary(p => p.Id, p => new SalePack(
                p.ProductId, p.Price, p.Components.OrderBy(c => c.ProductVariantId)
                    .Select(c => new PhysicalSaleItem(c.ProductVariantId, c.Quantity)).ToArray()));
            var offers = new List<CatalogPack>();
            var packSkus = new HashSet<int>();
            foreach (var pack in packsByProduct[group.Key])
            {
                var definition = definitions[pack.Id];
                if (matching != null && !definition.Components.Any(c => matching.Contains(c.SkuId))) continue;
                if (!SaleRules.Evaluate([new SaleLine(1, SaleMode.Pack, pack.Id, 1)], skus, definitions, false).CanProceed)
                    continue;
                var count = definition.Components.Min(c => Math.Min(int.MaxValue, prices[c.SkuId].AvailableStock) / c.Units);
                var components = definition.Components.Select(c =>
                {
                    packSkus.Add(c.SkuId);
                    var v = variants[c.SkuId];
                    return $"{v.Color} / {v.Size} · {v.SKU} × {c.Units}";
                }).ToArray();
                offers.Add(new(pack.Id, pack.Title, pack.Price, count, components));
            }
            var choices = new List<CatalogSku>();
            foreach (var v in variants.Values)
            {
                if (matching != null && !matching.Contains(v.Id)) continue;
                var price = prices[v.Id];
                decimal? retail = v.RetailSaleEnabled && price.CanSell && price.RetailFinalPrice > 0
                    ? price.RetailFinalPrice : null;
                decimal? wholesale = wholesaleApproved && v.WholesaleMinimumQuantity > 0 &&
                    v.WholesaleUnitPrice is > 0 && price.CostFloor is >= 0 && v.WholesaleUnitPrice >= price.CostFloor
                    ? v.WholesaleUnitPrice : null;
                if (retail == null && wholesale == null && !packSkus.Contains(v.Id)) continue;
                choices.Add(new(v.Id, v.SKU, v.Color, v.Size, price.ListPrice, retail, wholesale, price.AvailableStock));
            }
            if (choices.Count == 0) continue;
            var first = group.First();
            result.Add(new(first.ProductId, first.Title, first.Brand, first.Category,
                first.ImageUrl, first.ShortDescription, choices, offers, wholesaleApproved ? first.WholesaleMinimumQuantity : null));
        }
        return result;
    }
}
