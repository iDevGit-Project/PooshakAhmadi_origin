using Gbook.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;
using PooshakAhmadi.Application.Catalog;
using PooshakAhmadi.Application.Pricing;
using PooshakAhmadi.Domain.Entities;

namespace Gbook.Web.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CatalogController(IGenericRepository<ProductVariant> variants,
    IInventoryBasedPricingEngine pricing) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? category, int? brand, int? color, int? size,
        CancellationToken ct, int page = 1)
    {
        if (!ModelState.IsValid || page < 1 || page > int.MaxValue / CatalogQuery.PageSize) return BadRequest();
        return View(await CatalogQuery.ListAsync(variants, pricing, new(category, brand, color, size, page), ct));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, int? variant, CancellationToken ct)
    {
        if (!ModelState.IsValid || id <= 0) return NotFound();
        var item = await CatalogQuery.DetailsAsync(variants, pricing, id, ct);
        if (item == null) return NotFound();
        var selected = variant.HasValue ? item.Choices.SingleOrDefault(v => v.Id == variant) : item.Choices.First();
        return selected == null ? NotFound() : View((item, selected));
    }
}
