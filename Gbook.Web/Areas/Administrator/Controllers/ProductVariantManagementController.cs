using Gbook.Domain.Context;
using Gbook.Infrastructure.DbTools;
using Gbook.Web.Areas.Administrator.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Application.Interfaces;
using PooshakAhmadi.Application.Inventory.DTOs;
using PooshakAhmadi.Domain.Entities;
using PooshakAhmadi.Domain.Enums;
using System.Security.Claims;

namespace PooshakAhmadi.Web.Areas.Administrator.Controllers
{
    [Area("Administrator")]
    [Authorize]
    [Authorize(Policy = Permissions.Products.Edit)]
    public sealed class ProductVariantManagementController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly ILogger<ProductVariantManagementController> _logger;
        private readonly ICentralInventoryService _inventoryService;

        public ProductVariantManagementController(
            ApplicationDbContext db,
            ILogger<ProductVariantManagementController> logger,
            ICentralInventoryService inventoryService)
        {
            _db = db;
            _logger = logger;
            _inventoryService = inventoryService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int id, CancellationToken ct)
        {
            var product = await _db.Products.AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == id && !x.IsDeleted, ct);
            if (product == null) return NotFound();

            var variants = await _db.ProductVariants.AsNoTracking()
                .Where(x => x.ProductId == id && !x.IsDeleted)
                .Include(x => x.VariantAttributeValues)
                    .ThenInclude(x => x.ProductAttributeValue)
                .Include(x => x.VariantAttributeValues)
                    .ThenInclude(x => x.ProductAttribute)
                .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id)
                .ToListAsync(ct);

            var model = new VariantManagementPage
            {
                ProductId = product.Id,
                ProductTitle = product.Title,
                ProductActive = product.IsActive,
                Variants = variants.Select(v => new VariantRow
                {
                    Id = v.Id,
                    SKU = v.SKU,
                    Price = v.Price,
                    DiscountedPrice = v.DiscountedPrice,
                    IsDefault = v.IsDefault,
                    Color = v.VariantAttributeValues.FirstOrDefault(a =>
                        string.Equals(a.ProductAttribute.Code, "color", StringComparison.OrdinalIgnoreCase) && !a.IsDeleted)?.ProductAttributeValue?.Title ?? "—",
                    Size = v.VariantAttributeValues.FirstOrDefault(a =>
                        string.Equals(a.ProductAttribute.Code, "size", StringComparison.OrdinalIgnoreCase) && !a.IsDeleted)?.ProductAttributeValue?.Title ?? "—",
                    AvailableStock = 0 // Inventory integration belongs to D.14.6.2.
                }).ToList(),
                Input = new CreateVariantInput
                {
                    ProductId = product.Id,
                    Price = product.Price,
                    DiscountedPrice = product.DiscountedPrice
                }
            };
            ViewData["VariantRowVersions"] = variants.ToDictionary(
                v => v.Id,
                v => v.RowVersion == null ? "" : Convert.ToBase64String(v.RowVersion));
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateVariantInput input, CancellationToken ct)
        {
            var product = await _db.Products.SingleOrDefaultAsync(
                x => x.Id == input.ProductId && !x.IsDeleted, ct);
            if (product == null) return NotFound();
            if (product.IsActive)
            {
                TempData["VariantError"] = "قبل از تعریف تنوع‌های جدید، محصول را غیرفعال کنید.";
                return RedirectToAction(nameof(Index), new { id = input.ProductId });
            }
            if (input.Price <= 0 ||
                (input.DiscountedPrice.HasValue &&
                 (input.DiscountedPrice.Value <= 0 || input.DiscountedPrice.Value > input.Price)) ||
                string.IsNullOrWhiteSpace(input.SKU) || input.SKU.Trim().Length > 100 ||
                string.IsNullOrWhiteSpace(input.Color) || string.IsNullOrWhiteSpace(input.Size) ||
                input.Color.Trim().Length > 100 || input.Size.Trim().Length > 100)
            {
                TempData["VariantError"] = "مقادیر SKU، رنگ، سایز، قیمت و تعداد اولیه را بررسی کنید.";
                return RedirectToAction(nameof(Index), new { id = input.ProductId });
            }

            if (await _db.ProductVariants.IgnoreQueryFilters()
                .AnyAsync(x => x.SKU == input.SKU.Trim(), ct))
            {
                TempData["VariantError"] = "این SKU از قبل در سیستم وجود دارد.";
                return RedirectToAction(nameof(Index), new { id = input.ProductId });
            }

            int variantId = 0;
            try
            {
                // A single EF transaction for attributes, values, variant and links.
                await using (var tx = await _db.Database.BeginTransactionAsync(ct))
                {
                    var colorAttr = await GetOrCreateAttributeAsync("color", "رنگ", true, ct);
                    var sizeAttr = await GetOrCreateAttributeAsync("size", "سایز", false, ct);
                    var colorValue = await GetOrCreateValueAsync(colorAttr, input.Color.Trim(), ct);
                    var sizeValue = await GetOrCreateValueAsync(sizeAttr, input.Size.Trim(), ct);

                    var duplicateCombination = await _db.ProductVariants.AsNoTracking()
                        .Where(x => x.ProductId == product.Id && !x.IsDeleted)
                        .AnyAsync(x =>
                            x.VariantAttributeValues.Any(a => !a.IsDeleted &&
                                a.ProductAttributeId == colorAttr.Id && a.ProductAttributeValueId == colorValue.Id) &&
                            x.VariantAttributeValues.Any(a => !a.IsDeleted &&
                                a.ProductAttributeId == sizeAttr.Id && a.ProductAttributeValueId == sizeValue.Id), ct);
                    if (duplicateCombination)
                    {
                        TempData["VariantError"] = "این ترکیب رنگ و سایز قبلاً تعریف شده است.";
                        return RedirectToAction(nameof(Index), new { id = input.ProductId });
                    }

                    bool first = !await _db.ProductVariants.AnyAsync(x =>
                        x.ProductId == product.Id && !x.IsDeleted, ct);
                    var variant = new ProductVariant
                    {
                        ProductId = product.Id,
                        SKU = input.SKU.Trim(),
                        Price = input.Price,
                        DiscountedPrice = input.DiscountedPrice,
                        Stock = 0,
                        ReservedStock = 0,
                        IsDefault = first,
                        IsActive = true,
                        IsDeleted = false
                    };
                    _db.ProductVariants.Add(variant);
                    await _db.SaveChangesAsync(ct);
                    variantId = variant.Id;
                    _db.VariantAttributeValues.AddRange(
                        new VariantAttributeValue
                        {
                            ProductVariantId = variant.Id,
                            ProductAttributeId = colorAttr.Id,
                            ProductAttributeValueId = colorValue.Id,
                            IsActive = true,
                            IsDeleted = false
                        },
                        new VariantAttributeValue
                        {
                            ProductVariantId = variant.Id,
                            ProductAttributeId = sizeAttr.Id,
                            ProductAttributeValueId = sizeValue.Id,
                            IsActive = true,
                            IsDeleted = false
                        });
                    await EnsureAssignmentAsync(product.Id, colorAttr.Id, colorValue.Id, ct);
                    await EnsureAssignmentAsync(product.Id, sizeAttr.Id, sizeValue.Id, ct);
                    product.HasVariants = true;
                    _db.Products.Update(product);
                    await _db.SaveChangesAsync(ct);
                    await tx.CommitAsync(ct);
                }

                TempData["VariantSuccess"] = "تنوع محصول، رنگ، سایز و قیمت پایه SKU ثبت شد. موجودی انبار هنوز ثبت نشده است.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create/initialize variant for product {ProductId}; VariantId {VariantId}",
                    input.ProductId, variantId);
                TempData["VariantError"] = "ثبت تنوع کالا انجام نشد. اطلاعات را بررسی کنید.";
            }
            return RedirectToAction(nameof(Index), new { id = input.ProductId });
        }

        // D.14.6.1.2: controlled global price correction through the existing central service.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePrice(
            int productId,
            int variantId,
            Guid operationId,
            string? rowVersion,
            decimal price,
            decimal? discountedPrice,
            string? reason,
            CancellationToken ct)
        {
            IActionResult Back() => RedirectToAction(nameof(Index), new { id = productId });

            if (productId <= 0 || variantId <= 0 || operationId == Guid.Empty ||
                string.IsNullOrWhiteSpace(rowVersion) ||
                price <= 0 || price > 9999999999999999.99m || decimal.Round(price, 2) != price ||
                (discountedPrice.HasValue &&
                 (discountedPrice.Value <= 0 || discountedPrice.Value > price ||
                  decimal.Round(discountedPrice.Value, 2) != discountedPrice.Value)) ||
                (reason != null && reason.Length > 2000))
            {
                TempData["ErrorMessage"] = "اطلاعات قیمت، شناسه عملیات یا نسخه رکورد معتبر نیست.";
                return Back();
            }

            byte[] expectedVersion;
            try
            {
                expectedVersion = Convert.FromBase64String(rowVersion);
                if (expectedVersion.Length != 8) throw new FormatException();
            }
            catch (FormatException)
            {
                TempData["ErrorMessage"] = "نسخه رکورد قیمت معتبر نیست؛ صفحه را بازآوری کنید.";
                return Back();
            }

            // Do not trust the product id supplied in the form.
            var exists = await _db.ProductVariants.AsNoTracking().AnyAsync(x =>
                x.Id == variantId && x.ProductId == productId &&
                x.IsActive && !x.IsDeleted && !x.Product.IsDeleted, ct);
            if (!exists) return NotFound();

            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int actorId) || actorId <= 0)
            {
                TempData["ErrorMessage"] = "شناسه حساب مدیر معتبر نیست؛ مجدداً وارد شوید.";
                return Back();
            }

            try
            {
                var result = await _inventoryService.ChangePriceAsync(
                    new PriceChangeRequest
                    {
                        OperationId = operationId,
                        ProductVariantId = variantId,
                        WarehouseInventoryId = null,
                        PriceScope = PriceScope.Global,
                        ChangeType = PriceChangeType.Correction,
                        Price = price,
                        DiscountedPrice = discountedPrice,
                        ExpectedRowVersion = expectedVersion,
                        Reason = string.IsNullOrWhiteSpace(reason)
                            ? "اصلاح قیمت تنوع از پنل مدیریت"
                            : reason.Trim()
                    }, actorId, ct);

                TempData["SuccessMessage"] = result.IsDuplicateOperation
                    ? "این درخواست اصلاح قیمت قبلاً با موفقیت ثبت شده است."
                    : "قیمت تنوع با موفقیت اصلاح و تاریخچه آن ثبت شد.";
            }
            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogWarning(ex, "Price concurrency conflict for variant {VariantId}", variantId);
                TempData["ErrorMessage"] = "قیمت این SKU در فاصله ویرایش تغییر کرده است؛ صفحه را بازآوری و دوباره بررسی کنید.";
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid price correction for variant {VariantId}", variantId);
                TempData["ErrorMessage"] = ex.Message;
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Rejected price correction for variant {VariantId}", variantId);
                TempData["ErrorMessage"] = ex.Message;
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized price correction for variant {VariantId}", variantId);
                TempData["ErrorMessage"] = "مجوز مدیریتی لازم برای تغییر قیمت موجود نیست.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Price correction failure for variant {VariantId}", variantId);
                TempData["ErrorMessage"] = "اصلاح قیمت انجام نشد. جزئیات در گزارش خطای سرور ثبت شد.";
            }
            return Back();
        }

        private async Task<ProductAttribute> GetOrCreateAttributeAsync(
            string code, string title, bool color, CancellationToken ct)
        {
            var existing = await _db.ProductAttributes.IgnoreQueryFilters()
                .SingleOrDefaultAsync(x => x.Code == code, ct);
            if (existing != null)
            {
                if (existing.IsDeleted || !existing.IsActive || !existing.IsVariantAttribute)
                    throw new InvalidOperationException("ویژگی موجود با کد " + code + " برای تنوع کالا قابل استفاده نیست.");
                return existing;
            }
            var attribute = new ProductAttribute
            {
                Code = code,
                Title = title,
                IsVariantAttribute = true,
                IsFilterable = true,
                IsVisibleOnProductPage = true,
                IsColorSwatch = color,
                AllowMultipleValues = true,
                IsActive = true,
                IsDeleted = false
            };
            _db.ProductAttributes.Add(attribute);
            await _db.SaveChangesAsync(ct);
            return attribute;
        }

        private async Task<ProductAttributeValue> GetOrCreateValueAsync(
            ProductAttribute attribute, string title, CancellationToken ct)
        {
            var code = title.ToUpperInvariant();
            var existing = await _db.ProductAttributeValues.IgnoreQueryFilters()
                .SingleOrDefaultAsync(x => x.ProductAttributeId == attribute.Id && x.Code == code, ct);
            if (existing != null)
            {
                if (existing.IsDeleted || !existing.IsActive)
                    throw new InvalidOperationException("مقدار ویژگی قبلاً آرشیو یا غیرفعال شده است.");
                return existing;
            }
            var value = new ProductAttributeValue
            {
                ProductAttributeId = attribute.Id,
                Title = title,
                Code = code,
                IsActive = true,
                IsDeleted = false
            };
            _db.ProductAttributeValues.Add(value);
            await _db.SaveChangesAsync(ct);
            return value;
        }

        private async Task EnsureAssignmentAsync(
            int productId, int attributeId, int valueId, CancellationToken ct)
        {
            if (await _db.ProductAttributeAssignments.IgnoreQueryFilters().AnyAsync(x =>
                x.ProductId == productId && x.ProductAttributeId == attributeId &&
                x.ProductAttributeValueId == valueId, ct)) return;
            _db.ProductAttributeAssignments.Add(new ProductAttributeAssignment
            {
                ProductId = productId,
                ProductAttributeId = attributeId,
                ProductAttributeValueId = valueId,
                DisplayOrder = 0,
                IsActive = true,
                IsDeleted = false
            });
        }
    }
}
