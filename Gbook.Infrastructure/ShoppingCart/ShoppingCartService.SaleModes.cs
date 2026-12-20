using Gbook.Domain.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PooshakAhmadi.Application.Pricing;
using PooshakAhmadi.Infrastructure.Pricing;
using PooshakAhmadi.Application.ShoppingCart;
using PooshakAhmadi.Application.ShoppingCart.DTOs;
using PooshakAhmadi.Domain.Entities;
using PooshakAhmadi.Domain.Enums;

namespace PooshakAhmadi.Infrastructure.ShoppingCart;

public sealed partial class ShoppingCartService
{
    public async Task<CartSummaryResult> ConvertWholesaleToRetailAsync(CartAccessContext access,
        int cartItemId, byte[] expectedRowVersion, decimal confirmedRetailPrice, CancellationToken cancellationToken = default)
    {
        ValidateAccess(access);
        ValidateRowVersion(expectedRowVersion);
        var cartId = await ExecuteWriteAsync(async (db, ct) =>
        {
            var cart = await RequireCartAsync(db, access, ct);
            var wholesale = await db.CustomerShoppingCartItems.SingleOrDefaultAsync(item =>
                item.Id == cartItemId && item.CustomerShoppingCartId == cart.Id &&
                item.IsActive && item.SaleMode == SaleMode.Wholesale, ct)
                ?? throw new KeyNotFoundException("ردیف عمده یافت نشد.");
            CheckRowVersion(wholesale.RowVersion, expectedRowVersion);
            var retail = await db.CustomerShoppingCartItems.IgnoreQueryFilters().SingleOrDefaultAsync(item =>
                item.CustomerShoppingCartId == cart.Id && item.ProductVariantId == wholesale.ProductVariantId &&
                item.SaleMode == SaleMode.Retail, ct);

            var quantity = (long)wholesale.Quantity + (retail is { IsActive: true, IsDeleted: false } ? retail.Quantity : 0);
            if (quantity > MaxItemQuantity)
                throw new InvalidOperationException("تعداد پس از تبدیل از سقف خرید تکی بیشتر است.");

            var now = DateTime.UtcNow;
            wholesale.IsActive = false;
            wholesale.IsDeleted = true;
            wholesale.DeletedAt = now;
            if (retail == null)
            {
                retail = new CustomerShoppingCartItem
                {
                    CustomerShoppingCartId = cart.Id, ProductVariantId = wholesale.ProductVariantId,
                    SaleMode = SaleMode.Retail, AddedAt = now
                };
                db.CustomerShoppingCartItems.Add(retail);
            }

            retail.Quantity = (int)quantity;
            retail.IsActive = true;
            retail.IsDeleted = false;
            retail.DeletedAt = null;
            retail.LastQuantityUpdateAt = now;
            cart.LastActivityAt = now;
            await db.SaveChangesAsync(ct);
            var quote = await ReadSaleQuoteAsync(db, cart, ct);
            EnsureSaleQuantity(quote, retail.Id);
            if (quote.Lines.SingleOrDefault(line => line.Line.Id == retail.Id)?.UnitPrice != confirmedRetailPrice)
                throw new DbUpdateConcurrencyException("قیمت خرید تکی تغییر کرده است. قیمت جدید را تأیید کنید.");
            return cart.Id;
        }, cancellationToken);
        return await ReadSummaryAsync(cartId, cancellationToken);
    }

    private static Task<bool> IsWholesaleBuyerAsync(ApplicationDbContext db, int? customerId, CancellationToken ct) =>
        db.Set<Customer>().AnyAsync(c => c.Id == customerId && c.IsActive && c.IsWholesaleApproved, ct);

    private static IQueryable<CustomerShoppingCartItem> SaleItems(ApplicationDbContext db, int cartId) =>
        db.CustomerShoppingCartItems.AsNoTracking()
            .Include(x => x.ProductVariant).ThenInclude(v => v!.Product)
            .Include(x => x.SalePack).ThenInclude(p => p!.Product)
            .Include(x => x.SalePack).ThenInclude(p => p!.Components)
            .Where(x => x.CustomerShoppingCartId == cartId && x.IsActive && !x.IsDeleted);

    private async Task<(SaleQuote Quote, Dictionary<int, SmartPriceResult> Prices)> EvaluateSalesAsync(
        ApplicationDbContext db, CustomerShoppingCart cart, IReadOnlyList<CustomerShoppingCartItem> items,
        CancellationToken ct)
    {
        if (items.Count == 0) return (new SaleQuote([], []), new());
        var skuIds = items.SelectMany(item => item.ProductVariantId is int skuId ? new[] { skuId } :
            item.SalePack?.Components.Select(c => c.ProductVariantId) ?? Enumerable.Empty<int>())
            .Distinct().ToArray();
        var variants = await db.ProductVariants.AsNoTracking().Include(v => v.Product)
            .Where(v => skuIds.Contains(v.Id) && v.IsActive && v.Product.IsActive && !v.Product.IsDigital)
            .ToListAsync(ct);
        await using var priceScope = _scopeFactory.CreateAsyncScope();
        var pricing = priceScope.ServiceProvider.GetRequiredService<InventoryBasedPricingEngine>();
        var prices = new Dictionary<int, SmartPriceResult>();
        foreach (var productId in variants.Select(v => v.ProductId).Distinct())
        {
            try
            {
                foreach (var price in await pricing.PreviewOnlineAsync(db, productId, ct))
                    prices.Add(price.ProductVariantId, price);
            }
            catch (KeyNotFoundException)
            {
                // A product removed during evaluation has no purchasable quote.
            }
        }

        var skus = variants.Where(v => prices.ContainsKey(v.Id)).ToDictionary(v => v.Id, v =>
            new SaleSku(v.ProductId, true, v.Product.RetailSaleEnabled, v.Product.WholesaleMinimumQuantity,
                v.WholesaleUnitPrice, prices[v.Id]));
        var packs = items.Select(i => i.SalePack).OfType<ProductSalePack>()
            .Where(p => p.IsActive && p.Product is { IsActive: true, IsDigital: false })
            .DistinctBy(p => p.Id).ToDictionary(p => p.Id, p => new SalePack(
                p.ProductId, p.Price, p.Components.Select(c => new PhysicalSaleItem(c.ProductVariantId, c.Quantity)).ToArray()));
        var lines = items.Select(i => new SaleLine(i.Id, i.SaleMode, i.ProductVariantId ?? i.SalePackId ?? 0, i.Quantity)).ToArray();
        var approved = lines.Any(l => l.Mode == SaleMode.Wholesale) &&
            await IsWholesaleBuyerAsync(db, cart.CustomerId, ct);
        return (SaleRules.Evaluate(lines, skus, packs, approved), prices);
    }

    internal async Task<SaleQuote> ReadSaleQuoteAsync(ApplicationDbContext db, CustomerShoppingCart cart, CancellationToken ct)
    {
        var items = await SaleItems(db, cart.Id).ToListAsync(ct);
        return (await EvaluateSalesAsync(db, cart, items, ct)).Quote;
    }

    private async Task ValidateSaleQuantityAsync(ApplicationDbContext db, CustomerShoppingCart cart, int itemId, CancellationToken ct) =>
        EnsureSaleQuantity(await ReadSaleQuoteAsync(db, cart, ct), itemId);

    private static void EnsureSaleQuantity(SaleQuote quote, int itemId)
    {
        var issue = quote.Issues.FirstOrDefault(i => i.LineId == itemId && !i.RequiresWholesaleMinimum);
        if (issue != null) throw new InvalidOperationException(issue.Message);
    }
}
