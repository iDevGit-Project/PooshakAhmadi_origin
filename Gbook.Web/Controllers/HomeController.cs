using Gbook.Domain.Interfaces;
using Gbook.Web.Models;
using Gbook.Web.Services;
using PooshakAhmadi.Application.Catalog;
using PooshakAhmadi.Application.Pricing;
using PooshakAhmadi.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace Gbook.Web.Controllers
{
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        public async Task<IActionResult> Index(
            [FromServices] IGenericRepository<ProductVariant> variants,
            [FromServices] IGenericRepository<ProductSalePack> packs,
            [FromServices] IInventoryBasedPricingEngine pricing,
            [FromServices] ShopCartAccess shopper,
            CancellationToken ct)
        {
            var customer = await shopper.CustomerAsync(User, ct);
            var catalog = await CatalogQuery.ListAsync(variants, packs, pricing,
                new CatalogFilter(null, null, null, null), customer?.IsWholesaleApproved == true, ct);
            return View(catalog);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
