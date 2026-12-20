using System.ComponentModel;
using System.Globalization;
using Gbook.Domain.Common;
using Gbook.Domain.Context;
using Gbook.Infrastructure.DbTools;
using Gbook.Web.Areas.Administrator.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Domain.Entities;

namespace Gbook.Web.Areas.Administrator.Controllers;

[Area("Administrator")]
[Authorize(Roles = SystemRoles.Developer + "," + SystemRoles.SuperAdmin + "," + SystemRoles.Admin)]
[DisplayName("تنظیمات فروش")]
public sealed class SaleSettingsController(ApplicationDbContext db) : AdminBaseController
{
    private const string CustomerManagers = SystemRoles.Developer + "," + SystemRoles.SuperAdmin;

    [HttpGet, Authorize(Policy = Permissions.Products.Edit)]
    public async Task<IActionResult> Product(int id, CancellationToken ct)
    {
        var product = await db.Products.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id && !p.IsDigital, ct);
        if (product == null) return NotFound();

        var variants = await db.ProductVariants.AsNoTracking().Where(v => v.ProductId == id)
            .OrderBy(v => v.DisplayOrder).ThenBy(v => v.Id).ToListAsync(ct);
        var attributes = await db.VariantAttributeValues.AsNoTracking()
            .Where(a => a.ProductVariant.ProductId == id && a.IsActive && a.ProductAttribute.IsActive &&
                a.ProductAttributeValue.IsActive && (a.ProductAttribute.Code == "color" || a.ProductAttribute.Code == "size"))
            .OrderBy(a => a.ProductAttribute.Code)
            .Select(a => new { a.ProductVariantId, Title = a.ProductAttributeValue.Title }).ToListAsync(ct);
        var options = attributes.ToLookup(a => a.ProductVariantId, a => a.Title);
        var packs = await db.ProductSalePacks.AsNoTracking().Include(p => p.Components)
            .Where(p => p.ProductId == id).OrderBy(p => p.Id).ToListAsync(ct);
        return View(new ProductSalesView(id, product.Title, product.RetailSaleEnabled, product.WholesaleMinimumQuantity,
            Encode(product.RowVersion),
            variants.Select(v => new SaleVariantView(v.Id, v.SKU, string.Join(" / ", options[v.Id]), v.IsActive, v.WholesaleUnitPrice, Encode(v.RowVersion))).ToArray(),
            packs.Select(p => new SalePackView(p.Id, p.Title, p.Price, p.IsActive, Encode(p.RowVersion),
                p.Components.ToDictionary(c => c.ProductVariantId, c => c.Quantity))).ToArray()));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Policy = Permissions.Products.Edit)]
    [DisplayName("ذخیرهٔ فروش تکی و عمدهٔ محصول")]
    public async Task<IActionResult> SaveProduct(ProductSalesInput input, CancellationToken ct)
    {
        var product = await db.Products.SingleOrDefaultAsync(p => p.Id == input.Id && !p.IsDigital, ct);
        if (product == null) return NotFound();
        if (!ModelState.IsValid || input.WholesaleMinimum is <= 0 ||
            input.Prices.Select(p => p.VariantId).Distinct().Count() != input.Prices.Count)
            return ProductError(input.Id, "حداقل تعداد عمده یا ردیف‌های قیمت معتبر نیستند.");

        var ids = input.Prices.Select(p => p.VariantId).ToArray();
        var variants = await db.ProductVariants.Where(v => v.ProductId == input.Id && v.IsActive && ids.Contains(v.Id))
            .ToDictionaryAsync(v => v.Id, ct);
        if (variants.Count != ids.Length || !UseVersion(product, input.Version))
            return ProductError(input.Id, "اطلاعات محصول یا تنوع تغییر کرده است. صفحه را بازخوانی کنید.");

        foreach (var row in input.Prices)
        {
            var variant = variants[row.VariantId];
            if (!UseVersion(variant, row.Version))
                return ProductError(input.Id, "قیمت یا وضعیت تنوع تغییر کرده است. صفحه را بازخوانی کنید.");
            if (!string.IsNullOrWhiteSpace(row.Price))
            {
                if (!TryPrice(row.Price, out var price))
                    return ProductError(input.Id, "قیمت عمده را به تومان، به‌صورت عدد مثبت و با حداکثر دو رقم اعشار وارد کنید.");
                variant.WholesaleUnitPrice = price;
            }
            else
            {
                variant.WholesaleUnitPrice = null;
            }
        }

        product.RetailSaleEnabled = input.RetailEnabled;
        product.WholesaleMinimumQuantity = input.WholesaleMinimum;
        product.UpdatedAt = DateTime.UtcNow;
        return await SaveAndReturnAsync(nameof(Product), new { id = input.Id }, ct);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Policy = Permissions.Products.Edit)]
    [DisplayName("تعریف یا ویرایش پک")]
    public async Task<IActionResult> SavePack(SalePackInput input, CancellationToken ct)
    {
        if (!await db.Products.AnyAsync(p => p.Id == input.ProductId && !p.IsDigital, ct)) return NotFound();
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(input.Title) || !TryPrice(input.Price, out var price) ||
            input.Quantities.Any(q => q.Quantity < 0))
            return ProductError(input.ProductId, "عنوان، قیمت یا تعداد اجزای پک معتبر نیست.");

        var picked = input.Quantities.Where(q => q.Quantity > 0).ToArray();
        var ids = picked.Select(q => q.VariantId).Distinct().ToArray();
        if (picked.Length == 0 || ids.Length != picked.Length ||
            await db.ProductVariants.CountAsync(v => ids.Contains(v.Id) && v.IsActive && v.ProductId == input.ProductId, ct) != ids.Length)
            return ProductError(input.ProductId, "اجزای پک باید تنوع‌های فعال و غیرتکراری همین محصول باشند.");

        ProductSalePack pack;
        if (input.Id == 0)
        {
            pack = new ProductSalePack { ProductId = input.ProductId };
            db.ProductSalePacks.Add(pack);
        }
        else
        {
            var existing = await db.ProductSalePacks.Include(p => p.Components)
                .SingleOrDefaultAsync(p => p.Id == input.Id && p.ProductId == input.ProductId, ct);
            if (existing == null) return NotFound();
            if (!UseVersion(existing, input.Version))
                return ProductError(input.ProductId, "پک تغییر کرده است. صفحه را بازخوانی کنید.");
            pack = existing;
        }

        pack.Title = input.Title.Trim();
        pack.Price = price;
        pack.IsActive = input.Active;
        pack.UpdatedAt = DateTime.UtcNow;
        var quantities = picked.ToDictionary(q => q.VariantId, q => q.Quantity);
        foreach (var component in pack.Components.ToArray())
        {
            if (quantities.Remove(component.ProductVariantId, out var units))
                component.Quantity = units;
            else
                db.Remove(component);
        }
        foreach (var (variantId, units) in quantities)
            pack.Components.Add(new ProductSalePackComponent { ProductVariantId = variantId, Quantity = units });

        return await SaveAndReturnAsync(nameof(Product), new { id = input.ProductId }, ct);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Policy = Permissions.Products.Edit)]
    [DisplayName("غیرفعال‌کردن پک")]
    public async Task<IActionResult> DisablePack(int productId, int packId, string version, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest();
        var pack = await db.ProductSalePacks.SingleOrDefaultAsync(p => p.Id == packId && p.ProductId == productId, ct);
        if (pack == null) return NotFound();
        if (!UseVersion(pack, version)) return ProductError(productId, "پک تغییر کرده است. صفحه را بازخوانی کنید.");
        pack.IsActive = false;
        return await SaveAndReturnAsync(nameof(Product), new { id = productId }, ct);
    }

    [HttpGet, Authorize(Roles = CustomerManagers)]
    [DisplayName("مشاهدهٔ صلاحیت خرید عمده")]
    public async Task<IActionResult> Customers(string? search, int page = 1, CancellationToken ct = default)
    {
        if (!ModelState.IsValid || page < 1 || page > int.MaxValue / 25 || search?.Length > 80) return BadRequest();
        var term = search?.Trim() ?? "";
        var customers = db.Set<Customer>().AsNoTracking();
        if (term.Length > 0)
            customers = customers.Where(c => c.CustomerCode.Contains(term) ||
                (c.FirstName + " " + c.LastName).Contains(term));
        var batch = await customers.OrderBy(c => c.Id).Skip((page - 1) * 25).Take(26)
            .Select(c => new { c.Id, c.CustomerCode, c.FirstName, c.LastName, c.IsActive, c.IsWholesaleApproved, c.RowVersion })
            .ToListAsync(ct);
        var rows = batch.Take(25).Select(c => new CustomerSalesRow(c.Id, c.CustomerCode,
            c.FirstName + " " + c.LastName, c.IsActive, c.IsWholesaleApproved, Encode(c.RowVersion))).ToArray();
        return View(new CustomerSalesView(term, page, batch.Count > 25, rows));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = CustomerManagers)]
    [DisplayName("تأیید یا لغو صلاحیت خرید عمده")]
    public async Task<IActionResult> SetWholesaleApproval(int id, [Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired] bool approved, string version, string? search, int page,
        CancellationToken ct)
    {
        if (!ModelState.IsValid || page < 1 || search?.Length > 80) return BadRequest();
        var customer = await db.Set<Customer>().SingleOrDefaultAsync(c => c.Id == id, ct);
        if (customer == null) return NotFound();
        var route = new { search, page };
        if ((approved && !customer.IsActive) || !UseVersion(customer, version))
        {
            TempData["ErrorMessage"] = "وضعیت مشتری تغییر کرده یا حساب او غیرفعال است.";
            return RedirectToAction(nameof(Customers), route);
        }

        customer.IsWholesaleApproved = approved;
        return await SaveAndReturnAsync(nameof(Customers), route, ct);
    }

    private IActionResult ProductError(int id, string message)
    {
        TempData["ErrorMessage"] = message;
        return RedirectToAction(nameof(Product), new { id });
    }

    private async Task<IActionResult> SaveAndReturnAsync(string action, object route, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            TempData["SuccessMessage"] = "تنظیمات فروش ذخیره شد.";
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["ErrorMessage"] = "اطلاعات هم‌زمان تغییر کرده است. صفحه را بازخوانی کنید.";
        }
        return RedirectToAction(action, route);
    }

    private static string Encode(byte[]? version) => version == null ? "" : Convert.ToBase64String(version);

    private bool UseVersion(Gbook.Domain.Entities.BaseEntity entity, string? version)
    {
        if (entity.RowVersion is not { Length: 8 } || Encode(entity.RowVersion) != version) return false;
        db.Entry(entity).Property(x => x.RowVersion).OriginalValue = entity.RowVersion;
        return true;
    }

    private static bool TryPrice(string? text, out decimal amount)
    {
        var normalized = string.Concat((text ?? "").Trim().Select(c => c switch
        {
            >= '۰' and <= '۹' => (char)('0' + c - '۰'),
            >= '٠' and <= '٩' => (char)('0' + c - '٠'),
            '٫' => '.',
            _ => c
        }));
        return decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out amount)
            && amount > 0 && amount <= 9999999999999999.99m && decimal.Round(amount, 2) == amount;
    }
}
