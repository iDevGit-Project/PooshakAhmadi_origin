using System.Globalization;
using Gbook.Domain.Context;
using Gbook.Domain.Entities;
using Gbook.Web.Areas.Administrator.Models;
using Gbook.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Domain.Enums;

namespace Gbook.Web.Areas.Administrator.Controllers;

public partial class SiteSettingsController
{

    [HttpGet]
    public async Task<IActionResult> Shipping(int methodId, int rateId, [FromServices] ApplicationDbContext db,
        [FromServices] IWebHostEnvironment environment, CancellationToken ct)
    {
        if (!ModelState.IsValid || methodId < 0 || rateId < 0 || (rateId > 0 && methodId == 0)) return BadRequest();

        var methods = await db.ShippingMethods.AsNoTracking().OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id).ToListAsync(ct);
        var selected = methods.SingleOrDefault(x => x.Id == methodId);
        if (methodId != 0 && selected == null) return NotFound();

        var method = new ShippingMethodInput { Active = true };
        var rate = new ShippingRateInput { ShippingMethodId = methodId, Active = true };
        IReadOnlyList<ShippingRateRow> rates = [];
        if (selected != null)
        {
            method = new ShippingMethodInput
            {
                Id = selected.Id, Name = selected.Name, DisplayOrder = selected.DisplayOrder,
                Active = selected.IsActive, Version = Convert.ToBase64String(selected.RowVersion!)
            };

            var entries = await db.ShippingRates.AsNoTracking().Where(x => x.ShippingMethodId == methodId)
                .OrderBy(x => x.Scope).ThenBy(x => x.ProvinceCode).ThenBy(x => x.CityCode).ToListAsync(ct);
            var selectedRate = entries.SingleOrDefault(x => x.Id == rateId);
            if (rateId != 0 && selectedRate == null) return NotFound();

            if (entries.Count != 0)
            {
                var geography = await ShippingLocations.ReadAsync(environment, ct);
                rates = entries.Select(entry =>
                {
                    var province = geography.Provinces.SingleOrDefault(p => p.Code == entry.ProvinceCode);
                    var city = province?.Cities.SingleOrDefault(c => c.Code == entry.CityCode);
                    var destination = entry.Scope switch
                    {
                        ShippingRateScope.Country => "سراسر ایران",
                        ShippingRateScope.Province => province?.Name ?? entry.ProvinceCode,
                        _ => $"{province?.Name ?? entry.ProvinceCode} / {city?.Label ?? entry.CityCode}"
                    };
                    return new ShippingRateRow(entry.Id, destination ?? "محدودهٔ نامشخص", entry.Amount, entry.IsActive);
                }).ToArray();
            }

            if (selectedRate != null)
            {
                rate = new ShippingRateInput
                {
                    Id = selectedRate.Id, ShippingMethodId = selectedRate.ShippingMethodId, Scope = selectedRate.Scope,
                    ProvinceCode = selectedRate.ProvinceCode, CityCode = selectedRate.CityCode,
                    Amount = selectedRate.Amount.ToString("0", CultureInfo.InvariantCulture), Active = selectedRate.IsActive,
                    Version = Convert.ToBase64String(selectedRate.RowVersion!)
                };
            }
        }

        return View(new ShippingSettingsView(methods.Select(x => new ShippingMethodRow(x.Id, x.Name, x.DisplayOrder, x.IsActive))
            .ToArray(), method, rates, rate));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveShippingMethod([FromForm] ShippingMethodInput method,
        [FromServices] ApplicationDbContext db, CancellationToken ct)
    {
        if (method.Id < 0) return BadRequest();
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(method.Name))
            return ShippingError(method.Id, 0, "نام روش و ترتیب نمایش را بررسی کنید.");

        var saved = method.Id == 0 ? new ShippingMethod() :
            await db.ShippingMethods.SingleOrDefaultAsync(x => x.Id == method.Id, ct);
        if (saved == null) return NotFound();
        if (method.Id != 0 && !UseShippingVersion(saved, method.Version))
            return ShippingError(method.Id, 0, "روش ارسال تغییر کرده است. آخرین وضعیت را بررسی کنید.");

        saved.Name = method.Name.Trim();
        saved.DisplayOrder = method.DisplayOrder;
        saved.IsActive = method.Active;
        if (method.Id == 0) db.ShippingMethods.Add(saved);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ShippingError(method.Id, 0, "روش ارسال هم‌زمان تغییر کرده است. آخرین وضعیت را بررسی کنید.");
        }

        TempData["SuccessMessage"] = "تنظیمات روش ارسال ذخیره شد.";
        return RedirectToAction(nameof(Shipping), new { methodId = saved.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveShippingRate([FromForm] ShippingRateInput rate,
        [FromServices] ApplicationDbContext db, [FromServices] IWebHostEnvironment environment, CancellationToken ct)
    {
        if (rate.Id < 0 || rate.ShippingMethodId <= 0) return BadRequest();
        var amountText = OrderFilters.LatinDigits(rate.Amount?.Trim() ?? "");
        if (!ModelState.IsValid || !Enum.IsDefined(rate.Scope) || amountText.Length > 16 ||
            !decimal.TryParse(amountText, NumberStyles.None, CultureInfo.InvariantCulture, out var amount))
            return ShippingError(rate.ShippingMethodId, rate.Id, "محدوده و مبلغ صحیح تعرفه به تومان را بررسی کنید.");

        if (!await db.ShippingMethods.AnyAsync(x => x.Id == rate.ShippingMethodId, ct)) return NotFound();
        var provinceCode = rate.Scope == ShippingRateScope.Country ? null : rate.ProvinceCode;
        var cityCode = rate.Scope == ShippingRateScope.City ? rate.CityCode : null;
        if (rate.Scope != ShippingRateScope.Country)
        {
            var geography = await ShippingLocations.ReadAsync(environment, ct);
            var province = geography.Provinces.SingleOrDefault(p => p.Code == provinceCode);
            if (province == null || (rate.Scope == ShippingRateScope.City && !province.Cities.Any(c => c.Code == cityCode)))
                return ShippingError(rate.ShippingMethodId, rate.Id, "استان یا شهر انتخاب‌شده برای این محدوده معتبر نیست.");
        }

        var methodRates = db.ShippingRates.Where(x => x.ShippingMethodId == rate.ShippingMethodId);
        var saved = rate.Id == 0 ? new ShippingRate { ShippingMethodId = rate.ShippingMethodId } :
            await methodRates.SingleOrDefaultAsync(x => x.Id == rate.Id, ct);
        if (saved == null) return NotFound();
        if (rate.Id != 0 && !UseShippingVersion(saved, rate.Version))
            return ShippingError(rate.ShippingMethodId, rate.Id, "تعرفه تغییر کرده است. آخرین وضعیت را بررسی کنید.");
        if (await methodRates.AnyAsync(x => x.Id != rate.Id && x.Scope == rate.Scope &&
            x.ProvinceCode == provinceCode && x.CityCode == cityCode, ct))
            return ShippingError(rate.ShippingMethodId, rate.Id, "برای این محدوده تعرفه ثبت شده است. تعرفهٔ موجود را ویرایش کنید.");

        saved.Scope = rate.Scope;
        saved.ProvinceCode = provinceCode;
        saved.CityCode = cityCode;
        saved.Amount = amount;
        saved.IsActive = rate.Active;
        if (rate.Id == 0) db.ShippingRates.Add(saved);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ShippingError(rate.ShippingMethodId, rate.Id, "تعرفه هم‌زمان تغییر کرده است. آخرین وضعیت را بررسی کنید.");
        }
        catch (DbUpdateException ex) when (ex.GetBaseException() is SqlException { Number: 2601 or 2627 })
        {
            return ShippingError(rate.ShippingMethodId, rate.Id, "برای این محدوده هم‌زمان تعرفه‌ای ثبت شده است.");
        }

        TempData["SuccessMessage"] = "تعرفهٔ ارسال ذخیره شد.";
        return RedirectToAction(nameof(Shipping), new { methodId = rate.ShippingMethodId });
    }

    private IActionResult ShippingError(int methodId, int rateId, string message)
    {
        TempData["ErrorMessage"] = message;
        return RedirectToAction(nameof(Shipping), new { methodId, rateId });
    }

#nullable enable annotations
    private static bool UseShippingVersion(BaseEntity entity, string? version) =>
#nullable restore annotations
        entity.RowVersion is { Length: 8 } && Convert.ToBase64String(entity.RowVersion) == version;

}
