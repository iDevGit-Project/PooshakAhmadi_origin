using System.ComponentModel;
using System.Data;
using System.Globalization;
using Gbook.Domain.Common;
using Gbook.Domain.Context;
using Gbook.Infrastructure.DbTools;
using Gbook.Web.Areas.Administrator.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Application.Pricing;
using PooshakAhmadi.Domain.Entities;
using PooshakAhmadi.Domain.Enums;

namespace Gbook.Web.Areas.Administrator.Controllers;

[Area("Administrator")]
[Authorize(Roles = SystemRoles.Developer + "," + SystemRoles.SuperAdmin + "," + SystemRoles.Admin)]
[DisplayName("تنظیمات فروش")]
public sealed class SaleSettingsController(ApplicationDbContext db, IInventoryBasedPricingEngine pricing) : AdminBaseController
{
    private const string CustomerManagers = SystemRoles.Developer + "," + SystemRoles.SuperAdmin;

    [HttpGet, Authorize(Policy = Permissions.Products.Edit)]
    public Task<IActionResult> Product(int id, int festivalId, CancellationToken ct) =>
        ShowProductAsync(id, festivalId, null, ct);

#nullable enable annotations
    private async Task<IActionResult> ShowProductAsync(int id, int festivalId, FestivalPreviewInput? festival, CancellationToken ct)
#nullable restore annotations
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
        var saleVariants = variants.Select(v => new SaleVariantView(v.Id, v.SKU, string.Join(" / ", options[v.Id]),
            v.IsActive, v.WholesaleUnitPrice, Encode(v.RowVersion))).ToArray();
        var savedPeriods = await db.ProductFestivalPeriods.AsNoTracking().Where(p => p.ProductId == id)
            .OrderByDescending(p => p.StartsAtUtc).ThenByDescending(p => p.Id).ToListAsync(ct);
        var now = DateTime.UtcNow;
        var schedule = savedPeriods.Select(p => new FestivalScheduleRow(p.Id,
            p.Percentage.ToString("0.##", CultureInfo.InvariantCulture), FormatFestivalTime(p.StartsAtUtc),
            FormatFestivalTime(p.EndsAtUtc), FestivalStatus(p.IsActive, p.StartsAtUtc, p.EndsAtUtc, now),
            p.IsActive, Encode(p.RowVersion))).ToArray();
        var selected = schedule.SingleOrDefault(p => p.Id == festivalId);
        if (festivalId != 0 && selected == null) return NotFound();
        var festivalInput = festival ?? new FestivalPreviewInput
        {
            Id = selected?.Id ?? 0, Version = selected?.Version, Enabled = selected?.Enabled ?? true,
            Percentage = selected?.Percentage, StartsAt = selected?.StartsAt, EndsAt = selected?.EndsAt
        };
        var festivalPreview = await PreviewFestivalAsync(product, saleVariants, festivalInput, ct);
        return View(nameof(Product), new ProductSalesView(id, product.Title, product.RetailSaleEnabled, product.WholesaleMinimumQuantity,
            Encode(product.RowVersion), saleVariants,
            packs.Select(p => new SalePackView(p.Id, p.Title, p.Price, p.IsActive, Encode(p.RowVersion),
                p.Components.ToDictionary(c => c.ProductVariantId, c => c.Quantity))).ToArray(), festivalPreview with { Schedule = schedule }));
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
#nullable enable annotations
    public async Task<IActionResult> Customers(string? search, int page = 1, CancellationToken ct = default)
#nullable restore annotations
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
#nullable enable annotations
    public async Task<IActionResult> SetWholesaleApproval(int id, [Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired] bool approved, string version, string? search, int page,
#nullable restore annotations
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

    [HttpPost, ValidateAntiForgeryToken, Authorize(Policy = Permissions.Products.Edit)]
    [DisplayName("ذخیره یا پیش‌نمایش جشنوارهٔ محصول")]
    public async Task<IActionResult> SaveFestival(int productId, [FromForm] FestivalPreviewInput festival,
        [FromForm] string operation, CancellationToken ct)
    {
        if (operation == "preview")
        {
            festival.Requested = true;
            return await ShowProductAsync(productId, festival.Id, festival, ct);
        }
        if (operation != "save") return BadRequest();

        festival.Requested = false;
        var period = ValidateFestivalPeriod(festival);
        if (!ModelState.IsValid || period is null)
            return await ShowProductAsync(productId, festival.Id, festival, ct);

        var (percentage, startsAt, endsAt) = period.Value;
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            if (!await db.Products.AnyAsync(p => p.Id == productId && !p.IsDigital, ct)) return NotFound();

            var periods = db.ProductFestivalPeriods.Where(p => p.ProductId == productId);
            var existing = festival.Id == 0 ? null : await periods.SingleOrDefaultAsync(p => p.Id == festival.Id, ct);
            if (festival.Id != 0 && existing == null) return NotFound();
            if (existing != null && !UseVersion(existing, festival.Version))
                return FestivalConflict(productId, festival.Id);

            if (await periods.AnyAsync(p => p.Id != festival.Id && p.StartsAtUtc < endsAt && startsAt < p.EndsAtUtc, ct))
            {
                ModelState.AddModelError("festival.EndsAt", "این بازه با یکی از بازه‌های ثبت‌شدهٔ محصول هم‌پوشانی دارد.");
            }
            else
            {
                var entity = existing ?? new Gbook.Domain.Entities.ProductFestivalPeriod { ProductId = productId };
                entity.Percentage = percentage;
                entity.StartsAtUtc = startsAt;
                entity.EndsAtUtc = endsAt;
                entity.IsActive = festival.Enabled;
                entity.UpdatedAt = DateTime.UtcNow;
                if (existing == null) db.ProductFestivalPeriods.Add(entity);
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);

                TempData["SuccessMessage"] = "بازهٔ جشنواره ذخیره شد.";
                return RedirectToAction(nameof(Product), null, new { id = productId }, "festival-title");
            }
        }
        catch (Exception ex) when (ex is DbUpdateConcurrencyException || ex.GetBaseException() is SqlException { Number: 1205 })
        {
            return FestivalConflict(productId, festival.Id);
        }
        return await ShowProductAsync(productId, festival.Id, festival, ct);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Policy = Permissions.Products.Edit)]
    [DisplayName("غیرفعال‌کردن بازهٔ جشنواره")]
    public async Task<IActionResult> DisableFestival(int productId, int festivalId, string version, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest();
        var period = await db.ProductFestivalPeriods.SingleOrDefaultAsync(p => p.ProductId == productId &&
            p.Id == festivalId && !p.Product.IsDigital, ct);
        if (period == null) return NotFound();
        if (!UseVersion(period, version)) return FestivalConflict(productId, festivalId);
        if (!period.IsActive) return RedirectToAction(nameof(Product), null, new { id = productId }, "festival-title");

        period.IsActive = false;
        period.UpdatedAt = DateTime.UtcNow;
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return FestivalConflict(productId, festivalId);
        }

        TempData["SuccessMessage"] = "بازهٔ جشنواره غیرفعال شد.";
        return RedirectToAction(nameof(Product), null, new { id = productId }, "festival-title");
    }

    private IActionResult FestivalConflict(int productId, int festivalId)
    {
        TempData["WarningMessage"] = "بازه‌ها هم‌زمان تغییر کردند. آخرین وضعیت را بررسی کنید و دوباره اقدام کنید.";
        return RedirectToAction(nameof(Product), null, new { id = productId, festivalId }, "festival-title");
    }

    private async Task<FestivalPreviewView> PreviewFestivalAsync(Gbook.Domain.Entities.Product product,
        IReadOnlyList<SaleVariantView> variants, FestivalPreviewInput input, CancellationToken ct)
    {
        var period = input.Requested ? ValidateFestivalPeriod(input) : null;
        if (period is null || !ModelState.IsValid) return new(product.Id, input, null, []);

        var (percentage, startsAt, endsAt) = period.Value;
        var status = FestivalStatus(input.Enabled, startsAt, endsAt, DateTime.UtcNow);
        var prices = (await pricing.PreviewOnlineAsync(product.Id, ct))
            .Where(p => p.Scope == PriceScope.Global).ToDictionary(p => p.ProductVariantId);
        var rows = new List<FestivalPreviewRow>();
        foreach (var variant in variants.Where(v => v.Active))
        {
            if (!product.RetailSaleEnabled || !prices.TryGetValue(variant.Id, out var price) || !price.CanSell)
            {
                rows.Add(new(variant.Sku, null, null, "فعلاً برای فروش تکی قابل عرضه نیست."));
                continue;
            }

            var candidate = decimal.Round(price.ListPrice * (1 - percentage / 100m), 2, MidpointRounding.AwayFromZero);
#nullable enable annotations
            string? blocked = !input.Enabled ? "جشنواره غیرفعال است."
#nullable restore annotations
                : price.CostFloor is not >= 0 ? "بهای خرید معتبر در دسترس نیست."
                : candidate <= 0 || candidate < price.CostFloor ? "قیمت جشنواره از کف مجاز کمتر است."
                : candidate >= price.FinalPrice ? "قیمت فعلی کمتر یا برابر است."
                : null;
            rows.Add(new(variant.Sku, price.FinalPrice, blocked is null ? candidate : price.FinalPrice,
                blocked ?? "قیمت جشنواره برای این تنوع کمتر است."));
        }

        return new(product.Id, input, status, rows);
    }

    private (decimal Percentage, DateTime StartsAt, DateTime EndsAt)? ValidateFestivalPeriod(FestivalPreviewInput input)
    {
        if (!TryPrice(input.Percentage, out var percentage) || percentage >= 100)
            ModelState.AddModelError("festival.Percentage", "درصد باید بیشتر از صفر و کمتر از ۱۰۰، با حداکثر دو رقم اعشار باشد.");

        var startsAt = ReadFestivalTime(input.StartsAt, "festival.StartsAt");
        var endsAt = ReadFestivalTime(input.EndsAt, "festival.EndsAt");
        if (startsAt is not DateTime start || endsAt is not DateTime end) return null;
        if (end <= start)
            ModelState.AddModelError("festival.EndsAt", "زمان پایان باید بعد از زمان شروع باشد.");
        return ModelState.IsValid ? (percentage, start, end) : null;
    }

    private static string FestivalStatus(bool enabled, DateTime startsAt, DateTime endsAt, DateTime now) =>
        !enabled ? "غیرفعال" : now < startsAt ? "زمان‌بندی‌شده" : now >= endsAt ? "پایان‌یافته" : "در بازهٔ فعال";

    private static CultureInfo FestivalCulture()
    {
        var culture = new CultureInfo("fa-IR");
        culture.DateTimeFormat.Calendar = new PersianCalendar();
        return culture;
    }

    private static string FormatFestivalTime(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(utc, TimeZoneInfo.FindSystemTimeZoneById("Iran Standard Time"))
            .ToString("yyyy/MM/dd HH:mm", FestivalCulture());

#nullable enable annotations
    private DateTime? ReadFestivalTime(string? text, string field)
#nullable restore annotations
    {
        var culture = FestivalCulture();
        var iran = TimeZoneInfo.FindSystemTimeZoneById("Iran Standard Time");
        if (DateTime.TryParseExact(OrderFilters.LatinDigits(text?.Trim() ?? ""), "yyyy/MM/dd HH:mm", culture,
                DateTimeStyles.None, out var local) && !iran.IsInvalidTime(local) && !iran.IsAmbiguousTime(local))
            return TimeZoneInfo.ConvertTimeToUtc(local, iran);

        ModelState.AddModelError(field, "تاریخ و ساعت شمسی معتبر را با الگوی ۱۴۰۵/۰۹/۳۰ ۱۴:۳۰ وارد کنید.");
        return null;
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

#nullable enable annotations
    private static string Encode(byte[]? version) => version == null ? "" : Convert.ToBase64String(version);
#nullable restore annotations

#nullable enable annotations
    private bool UseVersion(Gbook.Domain.Entities.BaseEntity entity, string? version)
#nullable restore annotations
    {
        if (entity.RowVersion is not { Length: 8 } || Encode(entity.RowVersion) != version) return false;
        db.Entry(entity).Property(x => x.RowVersion).OriginalValue = entity.RowVersion;
        return true;
    }

#nullable enable annotations
    private static bool TryPrice(string? text, out decimal amount)
#nullable restore annotations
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
