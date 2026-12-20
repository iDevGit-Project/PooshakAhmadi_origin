using Gbook.Domain.Interfaces;
using Gbook.Web.Services;
using Microsoft.AspNetCore.Mvc;
using PooshakAhmadi.Application.Catalog;
using PooshakAhmadi.Application.Pricing;
using PooshakAhmadi.Domain.Entities;

namespace Gbook.Web.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CatalogController(IGenericRepository<ProductVariant> variants,
    IGenericRepository<ProductSalePack> packs, IInventoryBasedPricingEngine pricing, ShopCartAccess shopper) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? category, int? brand, int? color, int? size,
        CancellationToken ct, int page = 1)
    {
        if (!ModelState.IsValid || page < 1 || page > int.MaxValue / CatalogQuery.PageSize) return BadRequest();
        var customer = await shopper.CustomerAsync(User, ct);
        return View(await CatalogQuery.ListAsync(variants, packs, pricing, new(category, brand, color, size, page),
            customer?.IsWholesaleApproved == true, ct));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, int? variant, CancellationToken ct)
    {
        if (!ModelState.IsValid || id <= 0) return NotFound();
        var customer = await shopper.CustomerAsync(User, ct);
        var item = await CatalogQuery.DetailsAsync(variants, packs, pricing, id, customer?.IsWholesaleApproved == true, ct);
        if (item == null) return NotFound();
        var selected = variant.HasValue ? item.Choices.SingleOrDefault(v => v.Id == variant) : item.Choices.First();
        return selected == null ? NotFound() : View((item, selected));
    }
}
