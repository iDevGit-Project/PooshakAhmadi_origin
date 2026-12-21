#nullable enable
using PooshakAhmadi.Application.Pricing;
using PooshakAhmadi.Domain.Enums;

namespace PooshakAhmadi.Application.ShoppingCart;

// Prices, pack definitions, availability and buyer approval come from the server.

public sealed record SaleLine(int Id, SaleMode Mode, int SelectionId, int Quantity);
public sealed record PhysicalSaleItem(int SkuId, int Units);
public sealed record SaleSku(int ProductId, bool IsSellable, bool RetailEnabled, int? WholesaleMinimum,
    decimal? WholesalePrice, SmartPriceResult Pricing);
public sealed record SalePack(int ProductId, decimal Price, IReadOnlyList<PhysicalSaleItem> Components);
public sealed record SaleLineQuote(SaleLine Line, decimal UnitPrice, decimal Total, IReadOnlyList<PhysicalSaleItem> Items);
public sealed record SaleLineIssue(int LineId, string Message, bool RequiresWholesaleMinimum = false);
public sealed record SaleQuote(IReadOnlyList<SaleLineQuote> Lines, IReadOnlyList<SaleLineIssue> Issues)
{
    public bool CanProceed => Lines.Count > 0 && Issues.Count == 0;
    public decimal? Total => CanProceed ? Lines.Sum(line => line.Total) : null;

    // Compare against a previously shown server quote. A changed price can offset another line's change.
    public bool Matches(SaleQuote previous) =>
        CanProceed && previous.CanProceed && Lines.Count == previous.Lines.Count &&
        Lines.Zip(previous.Lines).All(pair => pair.First.Line == pair.Second.Line &&
            pair.First.UnitPrice == pair.Second.UnitPrice &&
            pair.First.Items.SequenceEqual(pair.Second.Items));
}

public static class SaleRules
{
    private const int MaxSkuQuantity = 100;
    private const decimal MaxAmount = 9999999999999999.99m;

    public static SaleQuote Evaluate(IReadOnlyList<SaleLine> lines,
        IReadOnlyDictionary<int, SaleSku> skus, IReadOnlyDictionary<int, SalePack> packs,
        bool approvedWholesaleBuyer)
    {
        var quotes = new List<SaleLineQuote>();
        var issues = new List<SaleLineIssue>();
        var lineIds = new HashSet<int>();
        var selections = new HashSet<(SaleMode, int)>();

        foreach (var line in lines)
        {
            if (line.Id <= 0 || !lineIds.Add(line.Id) || !selections.Add((line.Mode, line.SelectionId)) ||
                line.SelectionId <= 0 || line.Quantity <= 0 ||
                (line.Mode != SaleMode.Pack && line.Quantity > MaxSkuQuantity))
            {
                issues.Add(new(line.Id, "ردیف یا تعداد کالا معتبر نیست."));
                continue;
            }

            var quote = line.Mode switch
            {
                SaleMode.Retail => QuoteSku(line, skus, wholesale: false),
                SaleMode.Wholesale when approvedWholesaleBuyer => QuoteSku(line, skus, wholesale: true),
                SaleMode.Pack => QuotePack(line, skus, packs),
                _ => null
            };

            if (quote == null)
            {
                issues.Add(new(line.Id, "نوع فروش، صلاحیت خریدار یا قیمت این ردیف معتبر نیست."));
                continue;
            }

            quotes.Add(quote);
        }

        foreach (var product in quotes.Where(q => q.Line.Mode == SaleMode.Wholesale)
            .GroupBy(q => skus[q.Line.SelectionId].ProductId))
        {
            var quantity = product.Sum(q => (long)q.Line.Quantity);
            foreach (var quote in product.Where(q => quantity < skus[q.Line.SelectionId].WholesaleMinimum!.Value))
                issues.Add(new(quote.Line.Id, "تعداد عمده به حداقل تعیین‌شده برای محصول نرسیده است.", RequiresWholesaleMinimum: true));
        }

        var shortages = quotes.SelectMany(q => q.Items)
            .GroupBy(i => i.SkuId)
            .Where(sku => sku.Sum(i => (long)i.Units) > Math.Min(int.MaxValue, skus[sku.Key].Pricing.AvailableStock))
            .Select(sku => sku.Key).ToHashSet();
        foreach (var quote in quotes.Where(q => q.Items.Any(i => shortages.Contains(i.SkuId))))
            issues.Add(new(quote.Line.Id, "موجودی آزاد برای مجموع تعداد انتخاب‌شده کافی نیست."));

        if (quotes.Sum(q => q.Total) > MaxAmount)
        {
            foreach (var quote in quotes)
                issues.Add(new(quote.Line.Id, "مبلغ سفارش از محدودهٔ قابل ثبت بیشتر است."));
        }

        return new(quotes.OrderBy(q => q.Line.Id).ToArray(), issues.ToArray());
    }

    private static SaleLineQuote? QuoteSku(SaleLine line, IReadOnlyDictionary<int, SaleSku> skus, bool wholesale)
    {
        if (!TryGetSku(skus, line.SelectionId, out var sku)) return null;

        var price = sku.Pricing.RetailFinalPrice;
        if (wholesale)
        {
            if (sku.WholesaleMinimum is not > 0 || sku.WholesalePrice is not decimal configuredPrice ||
                sku.Pricing.CostFloor is not >= 0 || configuredPrice < sku.Pricing.CostFloor.Value)
                return null;
            price = configuredPrice;
        }
        else if (!sku.RetailEnabled || !sku.Pricing.CanSell)
        {
            return null;
        }

        return Quote(line, price, [new(line.SelectionId, line.Quantity)]);
    }

    private static SaleLineQuote? QuotePack(SaleLine line, IReadOnlyDictionary<int, SaleSku> skus,
        IReadOnlyDictionary<int, SalePack> packs)
    {
        if (!packs.TryGetValue(line.SelectionId, out var pack) ||
            pack.ProductId <= 0 || pack.Components.Count == 0 || !ValidAmount(pack.Price))
            return null;

        var items = new List<PhysicalSaleItem>();
        var seen = new HashSet<int>();
        decimal cost = 0;
        foreach (var component in pack.Components)
        {
            if (component.Units <= 0 || !seen.Add(component.SkuId) ||
                !TryGetSku(skus, component.SkuId, out var sku) || sku.ProductId != pack.ProductId ||
                sku.Pricing.CostFloor is not >= 0 || sku.Pricing.CostFloor.Value > MaxAmount)
                return null;

            cost += sku.Pricing.CostFloor.Value * component.Units;
            var units = (long)component.Units * line.Quantity;
            if (cost > pack.Price || units > int.MaxValue) return null;
            items.Add(new(component.SkuId, (int)units));
        }

        return Quote(line, pack.Price, items.OrderBy(i => i.SkuId).ToArray());
    }

    private static bool TryGetSku(IReadOnlyDictionary<int, SaleSku> skus, int id, out SaleSku sku) =>
        skus.TryGetValue(id, out sku!) && id > 0 && sku.IsSellable && sku.ProductId > 0 &&
        sku.Pricing.ProductVariantId == id && sku.Pricing.Scope == PriceScope.Global;

    private static bool ValidAmount(decimal amount) =>
        amount > 0 && amount <= MaxAmount && decimal.Round(amount, 2) == amount;

    private static SaleLineQuote? Quote(SaleLine line, decimal unitPrice, IReadOnlyList<PhysicalSaleItem> items) =>
        ValidAmount(unitPrice) && unitPrice * line.Quantity <= MaxAmount
            ? new(line, unitPrice, unitPrice * line.Quantity, items)
            : null;
}
