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

            // D.14.11.1.4 - TD-02: aggregate available stock per SKU.
            var variantIds = variants.Select(v => v.Id).ToList();

            var availableStockByVariant = new Dictionary<int, int>();

            if (variantIds.Count > 0)
            {
                availableStockByVariant = await _db.WarehouseInventories
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .Where(x => variantIds.Contains(x.ProductVariantId) &&
                        x.IsActive && !x.IsDeleted &&
                        x.Warehouse.IsActive && !x.Warehouse.IsDeleted)
                    .GroupBy(x => x.ProductVariantId)
                    .Select(g => new
                    {
                        ProductVariantId = g.Key,
                        AvailableStock = g.Sum(x => x.Stock - x.ReservedStock)
                    })
                    .ToDictionaryAsync(
                        x => x.ProductVariantId,
                        x => x.AvailableStock,
                        ct);
            }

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
                        string.Equals(
                            a.ProductAttribute.Code,
                            "color",
                            StringComparison.OrdinalIgnoreCase) &&
                        !a.IsDeleted)?.ProductAttributeValue?.Title ?? "—",

                    Size = v.VariantAttributeValues.FirstOrDefault(a =>
                        string.Equals(
                            a.ProductAttribute.Code,
                            "size",
                            StringComparison.OrdinalIgnoreCase) &&
                        !a.IsDeleted)?.ProductAttributeValue?.Title ?? "—",

                    AvailableStock = availableStockByVariant.TryGetValue(
                        v.Id, out var availableStock)
                            ? availableStock
                            : 0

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
                v => v.RowVersion == null
                    ? ""
                    : Convert.ToBase64String(v.RowVersion));

            // D.14.11.2.2.8 - SKU lifecycle UI data.
            ViewData["VariantActiveStates"] = variants.ToDictionary(v => v.Id, v => v.IsActive);

            var archivedVariants = await _db.ProductVariants
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(v => v.ProductId == id && v.IsDeleted)
                .OrderBy(v => v.Id)
                .ToListAsync(ct);

            ViewData["ArchivedVariants"] = archivedVariants.Select(v => new VariantRow
            {
                Id = v.Id,
                SKU = v.SKU,
                Price = v.Price,
                DiscountedPrice = v.DiscountedPrice
            }).ToList();

            ViewData["ArchivedVariantRowVersions"] = archivedVariants.ToDictionary(
                v => v.Id,
                v => v.RowVersion == null ? "" : Convert.ToBase64String(v.RowVersion));

            return View(model);
        }

        //[HttpGet]
        //public async Task<IActionResult> Index(int id, CancellationToken ct)
        //{
        //    var product = await _db.Products.AsNoTracking()
        //        .SingleOrDefaultAsync(x => x.Id == id && !x.IsDeleted, ct);
        //    if (product == null) return NotFound();

        //    var variants = await _db.ProductVariants.AsNoTracking()
        //        .Where(x => x.ProductId == id && !x.IsDeleted)
        //        .Include(x => x.VariantAttributeValues)
        //            .ThenInclude(x => x.ProductAttributeValue)
        //        .Include(x => x.VariantAttributeValues)
        //            .ThenInclude(x => x.ProductAttribute)
        //        .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id)
        //        .ToListAsync(ct);

        //    var model = new VariantManagementPage
        //    {
        //        ProductId = product.Id,
        //        ProductTitle = product.Title,
        //        ProductActive = product.IsActive,
        //        Variants = variants.Select(v => new VariantRow
        //        {
        //            Id = v.Id,
        //            SKU = v.SKU,
        //            Price = v.Price,
        //            DiscountedPrice = v.DiscountedPrice,
        //            IsDefault = v.IsDefault,
        //            Color = v.VariantAttributeValues.FirstOrDefault(a =>
        //                string.Equals(a.ProductAttribute.Code, "color", StringComparison.OrdinalIgnoreCase) && !a.IsDeleted)?.ProductAttributeValue?.Title ?? "—",
        //            Size = v.VariantAttributeValues.FirstOrDefault(a =>
        //                string.Equals(a.ProductAttribute.Code, "size", StringComparison.OrdinalIgnoreCase) && !a.IsDeleted)?.ProductAttributeValue?.Title ?? "—",
        //            AvailableStock = 0 // Inventory integration belongs to D.14.6.2.
        //        }).ToList(),
        //        Input = new CreateVariantInput
        //        {
        //            ProductId = product.Id,
        //            Price = product.Price,
        //            DiscountedPrice = product.DiscountedPrice
        //        }
        //    };
        //    ViewData["VariantRowVersions"] = variants.ToDictionary(
        //        v => v.Id,
        //        v => v.RowVersion == null ? "" : Convert.ToBase64String(v.RowVersion));
        //    return View(model);
        //}

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateVariantInput input, CancellationToken ct)
        {
            // ==========================================
            // D.14.11.1.5.4.1 - TD-07
            // Initial Input & Product Identity Validation
            // ==========================================

            if (input == null || input.ProductId <= 0)
            {
                return BadRequest("شناسه محصول یا اطلاعات ارسالی معتبر نیست.");
            }

            // ==========================================
            // Initial Model Binding & Validation Check
            // ==========================================

            if (!ModelState.IsValid)
            {
                TempData["VariantError"] =
                    "اطلاعات ارسالی برای ثبت تنوع کالا نامعتبر است.";

                return RedirectToAction(
                    nameof(Index),
                    new { id = input.ProductId });
            }

            // ==========================================
            // Load Product
            // ==========================================

            // ==========================================
            // Validate SKU, Attributes & Pricing
            // ==========================================

            if (input.Price <= 0 ||
                input.Price > 9999999999999999.99m ||
                decimal.Round(input.Price, 2) != input.Price ||

                (input.DiscountedPrice.HasValue &&
                 (input.DiscountedPrice.Value <= 0 ||
                  input.DiscountedPrice.Value > input.Price ||
                  decimal.Round(input.DiscountedPrice.Value, 2) !=
                      input.DiscountedPrice.Value)) ||

                string.IsNullOrWhiteSpace(input.SKU) ||
                input.SKU.Trim().Length > 100 ||

                string.IsNullOrWhiteSpace(input.Color) ||
                string.IsNullOrWhiteSpace(input.Size) ||

                input.Color.Trim().Length > 100 ||
                input.Size.Trim().Length > 100)
            {
                TempData["VariantError"] =
                    "مقادیر SKU، رنگ، سایز، قیمت پایه و قیمت تخفیف‌خورده را بررسی کنید.";

                return RedirectToAction(
                    nameof(Index),
                    new { id = input.ProductId });
            }

            int variantId = 0;

            try
            {
                // ==========================================
                // Single EF Core Transaction
                // Attributes, Values, Variant & Assignments
                // ==========================================

                await using (
                    var tx = await _db.Database.BeginTransactionAsync(
                         System.Data.IsolationLevel.Serializable, ct))
                {
                    var product = await _db.Products.IgnoreQueryFilters().SingleOrDefaultAsync(
                        x => x.Id == input.ProductId && !x.IsDeleted,
                        ct);

                    if (product == null)
                        return NotFound();

                    // ==========================================
                    // Validate Product Status
                    // ==========================================

                    if (product.IsActive)
                    {
                        TempData["VariantError"] =
                            "قبل از تعریف تنوع‌های جدید، محصول را غیرفعال کنید.";

                        return RedirectToAction(
                            nameof(Index),
                            new { id = input.ProductId });
                    }

                    // ==========================================
                    // Validate Unique SKU
                    // ==========================================

                    if (await _db.ProductVariants
                        .IgnoreQueryFilters()
                        .AnyAsync(
                            x => x.SKU == input.SKU.Trim(),
                            ct))
                    {
                        TempData["VariantError"] =
                            "این SKU از قبل در سیستم وجود دارد.";

                        return RedirectToAction(
                            nameof(Index),
                            new { id = input.ProductId });
                    }

                    // ======================================
                    // Get or Create Variant Attributes
                    // ======================================

                    var colorAttr = await GetOrCreateAttributeAsync(
                        "color",
                        "رنگ",
                        true,
                        ct);

                    var sizeAttr = await GetOrCreateAttributeAsync(
                        "size",
                        "سایز",
                        false,
                        ct);

                    var colorValue = await GetOrCreateValueAsync(
                        colorAttr,
                        input.Color.Trim(),
                        ct);

                    var sizeValue = await GetOrCreateValueAsync(
                        sizeAttr,
                        input.Size.Trim(),
                        ct);

                    // ======================================
                    // Validate Unique Color & Size Combination
                    // ======================================

                    var duplicateCombination = await _db.ProductVariants
                        .IgnoreQueryFilters()
                        .AsNoTracking()
                        .Where(x =>
                            x.ProductId == product.Id &&
                            !x.IsDeleted)
                        .AnyAsync(x =>

                            x.VariantAttributeValues.Any(a =>
                                !a.IsDeleted &&
                                a.ProductAttributeId == colorAttr.Id &&
                                a.ProductAttributeValueId == colorValue.Id) &&

                            x.VariantAttributeValues.Any(a =>
                                !a.IsDeleted &&
                                a.ProductAttributeId == sizeAttr.Id &&
                                a.ProductAttributeValueId == sizeValue.Id),

                            ct);

                    if (duplicateCombination)
                    {
                        TempData["VariantError"] =
                            "این ترکیب رنگ و سایز قبلاً تعریف شده است.";

                        return RedirectToAction(
                            nameof(Index),
                            new { id = input.ProductId });
                    }

                    // ======================================
                    // Determine Default Variant
                    // ======================================

                    var existingVariants = await _db.ProductVariants
                        .IgnoreQueryFilters()
                        .AsNoTracking()
                        .Where(x => x.ProductId == product.Id && !x.IsDeleted)
                        .Select(x => new { x.IsDefault, x.IsActive })
                        .ToListAsync(ct);

                    bool first = existingVariants.Count == 0;

                    if (!first &&
                        (existingVariants.Count(x => x.IsDefault) != 1 ||
                         !existingVariants.Any(x => x.IsDefault && x.IsActive)))
                    {
                        TempData["VariantError"] =
                            "تنوع پیش‌فرض محصول معتبر نیست. ابتدا وضعیت تنوع پیش‌فرض را اصلاح کنید.";

                        return RedirectToAction(nameof(Index), new { id = input.ProductId });
                    }

                    // ======================================
                    // Create Product Variant
                    // ======================================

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

                    // ======================================
                    // Register Variant Attribute Values
                    // ======================================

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

                    // ======================================
                    // Ensure Product Attribute Assignments
                    // ======================================

                    if (!await EnsureAssignmentAsync(product.Id, colorAttr.Id, colorValue.Id, ct) ||
                        !await EnsureAssignmentAsync(product.Id, sizeAttr.Id, sizeValue.Id, ct))
                    {
                        TempData["VariantError"] =
                            "ارتباط رنگ یا سایز با محصول غیرفعال یا آرشیوشده است. ابتدا وضعیت ارتباط را تعیین تکلیف کنید.";
                        return RedirectToAction(nameof(Index), new { id = input.ProductId });
                    }

                    // ======================================
                    // Update Product Variant Status
                    // ======================================

                    product.HasVariants = true;


                    await _db.SaveChangesAsync(ct);

                    // ======================================
                    // Commit Transaction
                    // ======================================

                    await tx.CommitAsync(ct);
                }

                // ==========================================
                // Success Notification
                // ==========================================

                TempData["VariantSuccess"] =
                    "تنوع محصول، رنگ، سایز و قیمت پایه SKU ثبت شد. موجودی انبار هنوز ثبت نشده است.";
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // ==========================================
                // Error Logging & Notification
                // ==========================================

                _logger.LogError(
                    ex,
                    "Failed to create/initialize variant for product {ProductId}; VariantId {VariantId}",
                    input.ProductId,
                    variantId);

                TempData["VariantError"] =
                    "ثبت تنوع کالا انجام نشد. اطلاعات را بررسی کنید.";
            }

            // ==========================================
            // Post / Redirect / Get
            // ==========================================

            return RedirectToAction(
                nameof(Index),
                new { id = input.ProductId });
        }

        // D.14.6.1.2: controlled global price correction through the existing central service.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePrice(
            int productId,
            int variantId,
            Guid operationId,
#nullable enable annotations
            string? rowVersion,
#nullable restore annotations
            decimal price,
            decimal? discountedPrice,
#nullable enable annotations
            string? reason,
#nullable restore annotations
            CancellationToken ct)
        {
            IActionResult Back() => RedirectToAction(
                nameof(Index),
                new { id = productId });

            // ==========================================
            // D.14.11.1.4.2.1 - TD-05
            // ASP.NET Core ModelState Validation
            // ==========================================

            if (productId <= 0 ||
                ModelState.GetFieldValidationState(nameof(productId)) ==
                Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Invalid)
            {
                return BadRequest("شناسه محصول نامعتبر است.");
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] =
                    "اطلاعات ارسالی برای تغییر قیمت کالا نامعتبر است.";

                return Back();
            }

            if (productId <= 0 ||
                variantId <= 0 ||
                operationId == Guid.Empty ||
                string.IsNullOrWhiteSpace(rowVersion) ||
                price <= 0 ||
                price > 9999999999999999.99m ||
                decimal.Round(price, 2) != price ||
                (discountedPrice.HasValue &&
                 (discountedPrice.Value <= 0 ||
                  discountedPrice.Value > price ||
                  decimal.Round(discountedPrice.Value, 2) != discountedPrice.Value)) ||
                (reason != null && reason.Length > 2000))
            {
                TempData["ErrorMessage"] =
                    "اطلاعات قیمت، شناسه عملیات یا نسخه رکورد معتبر نیست.";

                return Back();
            }

            byte[] expectedVersion;

            try
            {
                expectedVersion = Convert.FromBase64String(rowVersion);

                if (expectedVersion.Length != 8)
                    throw new FormatException();
            }
            catch (FormatException)
            {
                TempData["ErrorMessage"] =
                    "نسخه رکورد قیمت معتبر نیست؛ صفحه را بازآوری کنید.";

                return Back();
            }

            // Do not trust the product id supplied in the form.
            var exists = await _db.ProductVariants.AsNoTracking()
                .AnyAsync(x =>
                    x.Id == variantId &&
                    x.ProductId == productId &&
                    x.IsActive &&
                    !x.IsDeleted &&
                    !x.Product.IsDeleted,
                    ct);

            if (!exists) return NotFound();

            if (!int.TryParse(
                    User.FindFirstValue(ClaimTypes.NameIdentifier),
                    out int actorId) ||
                actorId <= 0)
            {
                TempData["ErrorMessage"] =
                    "شناسه حساب مدیر معتبر نیست؛ مجدداً وارد شوید.";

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
                _logger.LogWarning(
                    ex,
                    "Price concurrency conflict for variant {VariantId}",
                    variantId);

                TempData["ErrorMessage"] =
                    "قیمت این SKU در فاصله ویرایش تغییر کرده است؛ صفحه را بازآوری و دوباره بررسی کنید.";
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Invalid price correction for variant {VariantId}",
                    variantId);

                TempData["ErrorMessage"] = ex.Message;
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Rejected price correction for variant {VariantId}",
                    variantId);

                TempData["ErrorMessage"] = ex.Message;
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Unauthorized price correction for variant {VariantId}",
                    variantId);

                TempData["ErrorMessage"] =
                    "مجوز مدیریتی لازم برای تغییر قیمت موجود نیست.";
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(
                    ex,
                    "Price correction failure for variant {VariantId}",
                    variantId);

                TempData["ErrorMessage"] =
                    "اصلاح قیمت انجام نشد. جزئیات در گزارش خطای سرور ثبت شد.";
            }

            return Back();
        }

        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> UpdatePrice(int productId, int variantId, Guid operationId, string? rowVersion, decimal price, decimal? discountedPrice, string? reason, CancellationToken ct)
        //{

        //    IActionResult Back() => RedirectToAction(nameof(Index), new { id = productId });

        //    if (productId <= 0 || variantId <= 0 || operationId == Guid.Empty ||
        //        string.IsNullOrWhiteSpace(rowVersion) ||
        //        price <= 0 || price > 9999999999999999.99m || decimal.Round(price, 2) != price ||
        //        (discountedPrice.HasValue &&
        //         (discountedPrice.Value <= 0 || discountedPrice.Value > price ||
        //          decimal.Round(discountedPrice.Value, 2) != discountedPrice.Value)) ||
        //        (reason != null && reason.Length > 2000))
        //    {
        //        TempData["ErrorMessage"] = "اطلاعات قیمت، شناسه عملیات یا نسخه رکورد معتبر نیست.";
        //        return Back();
        //    }

        //    byte[] expectedVersion;
        //    try
        //    {
        //        expectedVersion = Convert.FromBase64String(rowVersion);
        //        if (expectedVersion.Length != 8) throw new FormatException();
        //    }
        //    catch (FormatException)
        //    {
        //        TempData["ErrorMessage"] = "نسخه رکورد قیمت معتبر نیست؛ صفحه را بازآوری کنید.";
        //        return Back();
        //    }

        //    // Do not trust the product id supplied in the form.
        //    var exists = await _db.ProductVariants.AsNoTracking().AnyAsync(x =>
        //        x.Id == variantId && x.ProductId == productId &&
        //        x.IsActive && !x.IsDeleted && !x.Product.IsDeleted, ct);
        //    if (!exists) return NotFound();

        //    if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int actorId) || actorId <= 0)
        //    {
        //        TempData["ErrorMessage"] = "شناسه حساب مدیر معتبر نیست؛ مجدداً وارد شوید.";
        //        return Back();
        //    }

        //    try
        //    {
        //        var result = await _inventoryService.ChangePriceAsync(
        //            new PriceChangeRequest
        //            {
        //                OperationId = operationId,
        //                ProductVariantId = variantId,
        //                WarehouseInventoryId = null,
        //                PriceScope = PriceScope.Global,
        //                ChangeType = PriceChangeType.Correction,
        //                Price = price,
        //                DiscountedPrice = discountedPrice,
        //                ExpectedRowVersion = expectedVersion,
        //                Reason = string.IsNullOrWhiteSpace(reason)
        //                    ? "اصلاح قیمت تنوع از پنل مدیریت"
        //                    : reason.Trim()
        //            }, actorId, ct);

        //        TempData["SuccessMessage"] = result.IsDuplicateOperation
        //            ? "این درخواست اصلاح قیمت قبلاً با موفقیت ثبت شده است."
        //            : "قیمت تنوع با موفقیت اصلاح و تاریخچه آن ثبت شد.";
        //    }
        //    catch (DbUpdateConcurrencyException ex)
        //    {
        //        _logger.LogWarning(ex, "Price concurrency conflict for variant {VariantId}", variantId);
        //        TempData["ErrorMessage"] = "قیمت این SKU در فاصله ویرایش تغییر کرده است؛ صفحه را بازآوری و دوباره بررسی کنید.";
        //    }
        //    catch (ArgumentException ex)
        //    {
        //        _logger.LogWarning(ex, "Invalid price correction for variant {VariantId}", variantId);
        //        TempData["ErrorMessage"] = ex.Message;
        //    }
        //    catch (InvalidOperationException ex)
        //    {
        //        _logger.LogWarning(ex, "Rejected price correction for variant {VariantId}", variantId);
        //        TempData["ErrorMessage"] = ex.Message;
        //    }
        //    catch (UnauthorizedAccessException ex)
        //    {
        //        _logger.LogWarning(ex, "Unauthorized price correction for variant {VariantId}", variantId);
        //        TempData["ErrorMessage"] = "مجوز مدیریتی لازم برای تغییر قیمت موجود نیست.";
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Price correction failure for variant {VariantId}", variantId);
        //        TempData["ErrorMessage"] = "اصلاح قیمت انجام نشد. جزئیات در گزارش خطای سرور ثبت شد.";
        //    }
        //    return Back();
        //}

        // ==========================================
        // D.14.11.2.2.3.2
        // POST: Set Default Product Variant
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
#nullable enable annotations
        public async Task<IActionResult> SetDefaultVariant(int productId, int variantId, string? rowVersion, CancellationToken ct)
#nullable restore annotations
        {
            IActionResult Back() => RedirectToAction(
                nameof(Index),
                new { id = productId });

            // ======================================
            // Validate Product Identity
            // ======================================

            if (productId <= 0 ||
                ModelState.GetFieldValidationState(nameof(productId)) ==
                Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Invalid)
            {
                return BadRequest("شناسه محصول معتبر نیست.");
            }

            // ======================================
            // Validate Input
            // ======================================

            if (!ModelState.IsValid ||
                variantId <= 0 ||
                string.IsNullOrWhiteSpace(rowVersion))
            {
                TempData["ErrorMessage"] =
                    "اطلاعات ارسالی برای تعیین تنوع پیش‌فرض معتبر نیست.";

                return Back();
            }

            // ======================================
            // Validate Current Actor Identity
            // ======================================

            if (!int.TryParse(
                    User.FindFirstValue(ClaimTypes.NameIdentifier),
                    out int actorUserId) ||
                actorUserId <= 0)
            {
                return Forbid();
            }

            // ======================================
            // Validate RowVersion
            // ======================================

            byte[] expectedRowVersion;

            try
            {
                expectedRowVersion =
                    Convert.FromBase64String(rowVersion);

                if (expectedRowVersion.Length != 8)
                {
                    throw new FormatException();
                }
            }
            catch (FormatException)
            {
                TempData["ErrorMessage"] =
                    "نسخه رکورد تنوع معتبر نیست. صفحه را مجدداً بارگذاری کنید.";

                return Back();
            }

            // ======================================
            // Set Default Variant
            // ======================================

            try
            {
                var previousDefaultVariantIds =
                    new List<int>();

                await using (
                    var tx = await _db.Database.BeginTransactionAsync(
                        System.Data.IsolationLevel.Serializable,
                        ct))
                {
                    // ==================================
                    // Validate Product
                    // ==================================

                    var product = await _db.Products
                        .IgnoreQueryFilters()
                        .AsNoTracking()
                        .SingleOrDefaultAsync(
                            x => x.Id == productId &&
                                 !x.IsDeleted,
                            ct);

                    if (product == null)
                    {
                        return NotFound();
                    }

                    if (!product.HasVariants)
                    {
                        TempData["ErrorMessage"] =
                            "ساختار تنوع‌های این محصول معتبر نیست.";

                        return Back();
                    }

                    // ==================================
                    // Load Current Product Variants
                    // ==================================

                    var variants = await _db.ProductVariants
                        .IgnoreQueryFilters()
                        .Where(x =>
                            x.ProductId == productId &&
                            !x.IsDeleted)
                        .OrderBy(x => x.Id)
                        .ToListAsync(ct);

                    // ==================================
                    // Validate Target Variant
                    // ==================================

                    var targetVariant = variants
                        .SingleOrDefault(x => x.Id == variantId);

                    if (targetVariant == null)
                    {
                        return NotFound();
                    }

                    if (!targetVariant.IsActive)
                    {
                        TempData["ErrorMessage"] =
                            "تنوع غیرفعال نمی‌تواند به‌عنوان تنوع پیش‌فرض انتخاب شود.";

                        return Back();
                    }

                    // ==================================
                    // Validate SKU Identity & Pricing
                    // ==================================

                    if (string.IsNullOrWhiteSpace(targetVariant.SKU) ||

                        targetVariant.Price <= 0 ||

                        targetVariant.Price >
                            9999999999999999.99m ||

                        decimal.Round(targetVariant.Price, 2) !=
                            targetVariant.Price ||

                        (targetVariant.DiscountedPrice.HasValue &&
                         (targetVariant.DiscountedPrice.Value <= 0 ||

                          targetVariant.DiscountedPrice.Value >
                              targetVariant.Price ||

                          decimal.Round(
                              targetVariant.DiscountedPrice.Value, 2) !=
                              targetVariant.DiscountedPrice.Value)))
                    {
                        TempData["ErrorMessage"] =
                            "شناسه SKU یا اطلاعات قیمت‌گذاری تنوع انتخاب‌شده معتبر نیست.";

                        return Back();
                    }

                    // ==================================
                    // Validate Current RowVersion
                    // ==================================

                    if (targetVariant.RowVersion == null ||
                        !System.Linq.Enumerable.SequenceEqual(
                            targetVariant.RowVersion,
                            expectedRowVersion))
                    {
                        TempData["ErrorMessage"] =
                            "اطلاعات تنوع توسط کاربر دیگری تغییر کرده است. " +
                            "صفحه را مجدداً بارگذاری کنید.";

                        return Back();
                    }

                    // ==================================
                    // Capture Previous Default Variants
                    // ==================================

                    var currentDefaults = variants
                        .Where(x => x.IsDefault)
                        .ToList();

                    previousDefaultVariantIds = currentDefaults
                        .Select(x => x.Id)
                        .ToList();

                    // ==================================
                    // Detect No-Op
                    // ==================================

                    if (targetVariant.IsDefault &&
                        currentDefaults.Count == 1)
                    {
                        TempData["InfoMessage"] =
                            "تنوع انتخاب‌شده در حال حاضر تنوع پیش‌فرض محصول است.";

                        return Back();
                    }

                    // ==================================
                    // Apply Expected RowVersion
                    // ==================================

                    _db.Entry(targetVariant)
                        .Property(x => x.RowVersion)
                        .OriginalValue = expectedRowVersion;

                    // ==================================
                    // Clear Previous Default Variants
                    // ==================================

                    var previousDefaults = currentDefaults
                        .Where(x => x.Id != targetVariant.Id)
                        .ToList();

                    foreach (var previousDefault in previousDefaults)
                    {
                        previousDefault.IsDefault = false;
                    }

                    // Persist old default changes first.
                    // Prevent potential unique index conflicts.

                    if (previousDefaults.Count > 0)
                    {
                        await _db.SaveChangesAsync(ct);
                    }

                    // ==================================
                    // Assign New Default Variant
                    // ==================================

                    if (!targetVariant.IsDefault)
                    {
                        targetVariant.IsDefault = true;

                        await _db.SaveChangesAsync(ct);
                    }

                    // ==================================
                    // Commit Transaction
                    // ==================================

                    await tx.CommitAsync(ct);
                }

                // ======================================
                // Structured Configuration Logging
                // ======================================

                try
                {
                    _logger.LogInformation(
                        "Default product variant updated. " +
                        "EventName: {EventName}, " +
                        "ActorUserId: {ActorUserId}, " +
                        "ProductId: {ProductId}, " +
                        "PreviousDefaultVariantIds: {PreviousDefaultVariantIds}, " +
                        "NewDefaultVariantId: {NewDefaultVariantId}, " +
                        "ChangedAtUtc: {ChangedAtUtc}",

                        "ProductDefaultVariantUpdated",

                        actorUserId,

                        productId,

                        string.Join(",", previousDefaultVariantIds),

                        variantId,

                        DateTime.UtcNow);
                }
                catch
                {
                    // Database transaction has already committed.
                }

                // ======================================
                // Success Notification
                // ======================================

                TempData["SuccessMessage"] =
                    "تنوع پیش‌فرض محصول با موفقیت تغییر کرد.";
            }

            // ======================================
            // Concurrency Conflict
            // ======================================

            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Default variant concurrency conflict. " +
                    "ProductId: {ProductId}, " +
                    "VariantId: {VariantId}, " +
                    "ActorUserId: {ActorUserId}",
                    productId,
                    variantId,
                    actorUserId);

                TempData["ErrorMessage"] =
                    "اطلاعات تنوع محصول تغییر کرده است. " +
                    "صفحه را مجدداً بارگذاری کنید.";
            }

            // ======================================
            // Database Error
            // ======================================

            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "Default variant database error. " +
                    "ProductId: {ProductId}, " +
                    "VariantId: {VariantId}, " +
                    "ActorUserId: {ActorUserId}",
                    productId,
                    variantId,
                    actorUserId);

                TempData["ErrorMessage"] =
                    "خطا در ذخیره تنوع پیش‌فرض محصول.";
            }

            // ======================================
            // Unexpected Error
            // ======================================

            catch (Exception ex) when (
                ex is not OperationCanceledException)
            {
                _logger.LogError(
                    ex,
                    "Unexpected default variant error. " +
                    "ProductId: {ProductId}, " +
                    "VariantId: {VariantId}, " +
                    "ActorUserId: {ActorUserId}",
                    productId,
                    variantId,
                    actorUserId);

                TempData["ErrorMessage"] =
                    "خطای غیرمنتظره هنگام تغییر تنوع پیش‌فرض محصول.";
            }

            return Back();
        }


        // ==========================================
        // D.14.11.2.2.4.3
        // POST: Toggle Product Variant Status
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
#nullable enable annotations
        public async Task<IActionResult> ToggleVariantStatus(int productId, int variantId, string? rowVersion, CancellationToken ct)
#nullable restore annotations
        {
            IActionResult Back() => RedirectToAction(
                nameof(Index),
                new { id = productId });

            // ======================================
            // 1. Validate Product Identity
            // ======================================

            if (productId <= 0 ||
                ModelState.GetFieldValidationState(nameof(productId)) ==
                Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Invalid)
            {
                return BadRequest("شناسه محصول معتبر نیست.");
            }

            // ======================================
            // 2. Validate Request
            // ======================================

            if (!ModelState.IsValid ||
                variantId <= 0 ||
                string.IsNullOrWhiteSpace(rowVersion))
            {
                TempData["ErrorMessage"] =
                    "اطلاعات ارسالی برای تغییر وضعیت تنوع معتبر نیست.";

                return Back();
            }

            // ======================================
            // 3. Validate Actor Identity
            // ======================================

            if (!int.TryParse(
                    User.FindFirstValue(ClaimTypes.NameIdentifier),
                    out int actorUserId) ||
                actorUserId <= 0)
            {
                return Forbid();
            }

            // ======================================
            // 4. Validate RowVersion
            // ======================================

            byte[] expectedRowVersion;

            try
            {
                expectedRowVersion =
                    Convert.FromBase64String(rowVersion);

                if (expectedRowVersion.Length != 8)
                {
                    throw new FormatException();
                }
            }
            catch (FormatException)
            {
                TempData["ErrorMessage"] =
                    "نسخه رکورد تنوع معتبر نیست. صفحه را مجدداً بارگذاری کنید.";

                return Back();
            }

            bool previousStatus = false;
            bool newStatus = false;

            try
            {
                // ==================================
                // 5. Begin Serializable Transaction
                // ==================================

                await using (
                    var tx = await _db.Database.BeginTransactionAsync(
                        System.Data.IsolationLevel.Serializable,
                        ct))
                {
                    // ==============================
                    // 6. Load Product
                    // ==============================

                    var product = await _db.Products
                        .IgnoreQueryFilters()
                        .AsNoTracking()
                        .SingleOrDefaultAsync(
                            x => x.Id == productId &&
                                 !x.IsDeleted,
                            ct);

                    if (product == null)
                    {
                        return NotFound();
                    }

                    if (!product.HasVariants)
                    {
                        TempData["ErrorMessage"] =
                            "ساختار تنوع‌های محصول معتبر نیست.";

                        return Back();
                    }

                    // ==============================
                    // 7. Load Product Variants
                    // ==============================

                    var variants = await _db.ProductVariants
                        .IgnoreQueryFilters()
                        .Where(x =>
                            x.ProductId == productId &&
                            !x.IsDeleted)
                        .OrderBy(x => x.Id)
                        .ToListAsync(ct);

                    var targetVariant = variants
                        .SingleOrDefault(x => x.Id == variantId);

                    if (targetVariant == null)
                    {
                        return NotFound();
                    }

                    // ==============================
                    // 8. Validate Concurrency
                    // ==============================

                    if (targetVariant.RowVersion == null ||
                        !System.Linq.Enumerable.SequenceEqual(
                            targetVariant.RowVersion,
                            expectedRowVersion))
                    {
                        TempData["ErrorMessage"] =
                            "اطلاعات تنوع توسط کاربر دیگری تغییر کرده است. " +
                            "صفحه را مجدداً بارگذاری کنید.";

                        return Back();
                    }

                    previousStatus = targetVariant.IsActive;
                    newStatus = !previousStatus;

                    // ==============================
                    // 9. Validate Activation
                    // ==============================

                    if (newStatus)
                    {
                        if (string.IsNullOrWhiteSpace(
                                targetVariant.SKU) ||

                            targetVariant.SKU.Trim().Length > 100 ||

                            targetVariant.Price <= 0 ||

                            targetVariant.Price >
                                9999999999999999.99m ||

                            decimal.Round(
                                targetVariant.Price, 2) !=
                                targetVariant.Price ||

                            (targetVariant.DiscountedPrice.HasValue &&
                             (
                                 targetVariant.DiscountedPrice.Value <= 0 ||

                                 targetVariant.DiscountedPrice.Value >
                                     targetVariant.Price ||

                                 decimal.Round(
                                     targetVariant.DiscountedPrice.Value, 2) !=
                                     targetVariant.DiscountedPrice.Value
                             )))
                        {
                            TempData["ErrorMessage"] =
                                "شناسه SKU یا اطلاعات قیمت‌گذاری تنوع معتبر نیست.";

                            return Back();
                        }

                        if (!await HasValidActivationAttributesAsync(productId, variantId, ct))
                        {
                            TempData["ErrorMessage"] =
                                "رنگ، سایز یا ارتباط ویژگی‌های تنوع معتبر نیست یا ترکیب تکراری است. ابتدا اطلاعات مرتبط را بررسی کنید.";
                            return Back();
                        }

                        // Preserve publication invariants
                        // for an already active product.

                        if (product.IsActive)
                        {
                            var defaults = variants
                                .Where(x => x.IsDefault)
                                .ToList();

                            if (defaults.Count != 1 ||
                                (!defaults[0].IsActive &&
                                 defaults[0].Id != targetVariant.Id))
                            {
                                TempData["ErrorMessage"] =
                                    "ابتدا وضعیت تنوع پیش‌فرض محصول را اصلاح کنید.";

                                return Back();
                            }
                        }
                    }

                    // ==============================
                    // 10. Validate Deactivation
                    // ==============================

                    else
                    {
                        // --------------------------
                        // Protect Default Variant
                        // --------------------------

                        if (targetVariant.IsDefault)
                        {
                            TempData["ErrorMessage"] =
                                "امکان غیرفعال‌سازی تنوع پیش‌فرض وجود ندارد. " +
                                "ابتدا تنوع پیش‌فرض دیگری انتخاب کنید.";

                            return Back();
                        }

                        // --------------------------
                        // Protect Last Active SKU
                        // --------------------------

                        if (product.IsActive &&
                            variants.Count(x => x.IsActive) <= 1)
                        {
                            TempData["ErrorMessage"] =
                                "امکان غیرفعال‌سازی آخرین تنوع فعال " +
                                "محصول منتشرشده وجود ندارد.";

                            return Back();
                        }

                        // --------------------------
                        // Protect Reserved Inventory
                        // --------------------------

                        bool hasReservedStock =
                            await _db.WarehouseInventories
                                .IgnoreQueryFilters()
                                .AsNoTracking()
                                .AnyAsync(x =>
                                    x.ProductVariantId == variantId &&
                                    x.ReservedStock > 0,
                                    ct);

                        bool hasActiveReservations =
                            await HasActiveVariantReservationsAsync(
                                variantId,
                                ct);

                        if (hasReservedStock ||
                            targetVariant.ReservedStock > 0 ||
                            hasActiveReservations)
                        {
                            TempData["ErrorMessage"] =
                                "این تنوع دارای موجودی رزروشده یا رزرو فعال است. " +
                                "ابتدا وضعیت رزروهای مرتبط را تعیین تکلیف کنید.";

                            return Back();
                        }
                    }

                    // ==============================
                    // 11. Apply Expected RowVersion
                    // ==============================

                    _db.Entry(targetVariant)
                        .Property(x => x.RowVersion)
                        .OriginalValue = expectedRowVersion;

                    // ==============================
                    // 12. Update Variant Status
                    // ==============================

                    targetVariant.IsActive = newStatus;

                    // Do not modify:
                    // Stock
                    // ReservedStock
                    // Price
                    // DiscountedPrice
                    // IsDefault
                    // IsDeleted

                    await _db.SaveChangesAsync(ct);

                    // ==============================
                    // 13. Commit Transaction
                    // ==============================

                    await tx.CommitAsync(ct);
                }
            }

            // ======================================
            // 14. Concurrency Conflict
            // ======================================

            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Variant status concurrency conflict. " +
                    "ProductId: {ProductId}, " +
                    "VariantId: {VariantId}, " +
                    "ActorUserId: {ActorUserId}",
                    productId,
                    variantId,
                    actorUserId);

                TempData["ErrorMessage"] =
                    "وضعیت تنوع تغییر کرده است. " +
                    "صفحه را مجدداً بارگذاری کنید.";

                return Back();
            }

            // ======================================
            // 15. Database Error
            // ======================================

            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "Variant status database error. " +
                    "ProductId: {ProductId}, " +
                    "VariantId: {VariantId}, " +
                    "ActorUserId: {ActorUserId}",
                    productId,
                    variantId,
                    actorUserId);

                TempData["ErrorMessage"] =
                    "خطا در ذخیره وضعیت تنوع محصول.";

                return Back();
            }

            // ======================================
            // 16. Unexpected Error
            // ======================================

            catch (Exception ex) when (
                ex is not OperationCanceledException)
            {
                _logger.LogError(
                    ex,
                    "Unexpected variant status error. " +
                    "ProductId: {ProductId}, " +
                    "VariantId: {VariantId}, " +
                    "ActorUserId: {ActorUserId}",
                    productId,
                    variantId,
                    actorUserId);

                TempData["ErrorMessage"] =
                    "خطای غیرمنتظره هنگام تغییر وضعیت تنوع محصول.";

                return Back();
            }

            // ======================================
            // 17. Structured Configuration Logging
            // ======================================

            // Logging is performed after a successful
            // database commit. A logging failure must
            // not be reported as a database failure.

            try
            {
                _logger.LogInformation(
                    "Product variant status updated. " +
                    "EventName: {EventName}, " +
                    "ActorUserId: {ActorUserId}, " +
                    "ProductId: {ProductId}, " +
                    "VariantId: {VariantId}, " +
                    "PreviousStatus: {PreviousStatus}, " +
                    "NewStatus: {NewStatus}, " +
                    "ChangedAtUtc: {ChangedAtUtc}",

                    "ProductVariantStatusUpdated",

                    actorUserId,

                    productId,

                    variantId,

                    previousStatus,

                    newStatus,

                    DateTime.UtcNow);
            }
            catch
            {
                // The database transaction has already
                // been committed successfully.
            }

            // ======================================
            // 18. Success Notification
            // ======================================

            TempData["SuccessMessage"] = newStatus
                ? "تنوع محصول با موفقیت فعال شد."
                : "تنوع محصول با موفقیت غیرفعال شد.";

            return Back();
        }

        // ==========================================
        // D.14.11.2.2.5.2
        // POST: Soft Delete Product Variant
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
#nullable enable annotations
        public async Task<IActionResult> DeleteVariant(int productId, int variantId, string? rowVersion, CancellationToken ct)
#nullable restore annotations
        {
            IActionResult Back() => RedirectToAction(
                nameof(Index),
                new { id = productId });

            // ======================================
            // 1. Validate Request
            // ======================================

            if (productId <= 0 ||
                ModelState.GetFieldValidationState(nameof(productId)) ==
                Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Invalid)
            {
                return BadRequest("شناسه محصول معتبر نیست.");
            }

            if (!ModelState.IsValid ||
                variantId <= 0 ||
                string.IsNullOrWhiteSpace(rowVersion))
            {
                TempData["ErrorMessage"] =
                    "اطلاعات ارسالی برای حذف تنوع معتبر نیست.";

                return Back();
            }

            // ======================================
            // 2. Validate Actor Identity
            // ======================================

            if (!int.TryParse(
                    User.FindFirstValue(ClaimTypes.NameIdentifier),
                    out int actorUserId) ||
                actorUserId <= 0)
            {
                return Forbid();
            }

            // ======================================
            // 3. Validate RowVersion
            // ======================================

            byte[] expectedRowVersion;

            try
            {
                expectedRowVersion =
                    Convert.FromBase64String(rowVersion);

                if (expectedRowVersion.Length != 8)
                {
                    throw new FormatException();
                }
            }
            catch (FormatException)
            {
                TempData["ErrorMessage"] =
                    "نسخه رکورد تنوع معتبر نیست. صفحه را مجدداً بارگذاری کنید.";

                return Back();
            }

            try
            {
                // ==================================
                // 4. Begin Transaction
                // ==================================

                await using (
                    var tx = await _db.Database.BeginTransactionAsync(
                        System.Data.IsolationLevel.Serializable,
                        ct))
                {
                    // ==============================
                    // 5. Load Product
                    // ==============================

                    var product = await _db.Products
                        .IgnoreQueryFilters()
                        .SingleOrDefaultAsync(
                            x => x.Id == productId &&
                                 !x.IsDeleted,
                            ct);

                    if (product == null)
                    {
                        return NotFound();
                    }

                    if (product.IsActive)
                    {
                        TempData["ErrorMessage"] =
                            "قبل از حذف تنوع، محصول اصلی را غیرفعال کنید.";

                        return Back();
                    }

                    // ==============================
                    // 6. Load Product Variants
                    // ==============================

                    var variants = await _db.ProductVariants
                        .IgnoreQueryFilters()
                        .Where(x =>
                            x.ProductId == productId &&
                            !x.IsDeleted)
                        .OrderBy(x => x.Id)
                        .ToListAsync(ct);

                    var targetVariant = variants
                        .SingleOrDefault(x => x.Id == variantId);

                    if (targetVariant == null)
                    {
                        return NotFound();
                    }

                    // ==============================
                    // 7. Validate RowVersion
                    // ==============================

                    if (targetVariant.RowVersion == null ||
                        !System.Linq.Enumerable.SequenceEqual(
                            targetVariant.RowVersion,
                            expectedRowVersion))
                    {
                        TempData["ErrorMessage"] =
                            "اطلاعات تنوع تغییر کرده است. " +
                            "صفحه را مجدداً بارگذاری کنید.";

                        return Back();
                    }

                    // ==============================
                    // 8. Protect Default Variant
                    // ==============================

                    if (targetVariant.IsDefault &&
                        variants.Count > 1)
                    {
                        TempData["ErrorMessage"] =
                            "امکان حذف تنوع پیش‌فرض وجود ندارد. " +
                            "ابتدا تنوع پیش‌فرض دیگری انتخاب کنید.";

                        return Back();
                    }

                    // ==============================
                    // 9. Protect Legacy Inventory
                    // ==============================

                    if (targetVariant.Stock > 0 ||
                        targetVariant.ReservedStock > 0)
                    {
                        TempData["ErrorMessage"] =
                            "تنوع انتخاب‌شده دارای موجودی یا رزرو ثبت‌شده است.";

                        return Back();
                    }

                    // ==============================
                    // 10. Protect Central Inventory
                    // ==============================

                    bool hasStockOrReservation =
                        await _db.WarehouseInventories
                            .IgnoreQueryFilters()
                            .AsNoTracking()
                            .AnyAsync(x =>
                                x.ProductVariantId == variantId &&
                                (
                                    x.Stock > 0 ||
                                    x.ReservedStock > 0
                                ),
                                ct);

                    bool hasActiveReservations =
                        await HasActiveVariantReservationsAsync(
                            variantId,
                            ct);

                    if (hasStockOrReservation ||
                        hasActiveReservations)
                    {
                        TempData["ErrorMessage"] =
                            "امکان حذف تنوع وجود ندارد؛ " +
                            "این تنوع دارای موجودی، موجودی رزروشده " +
                            "یا رزرو فعال در انبار است.";

                        return Back();
                    }

                    // ==============================
                    // 11. Apply Expected RowVersion
                    // ==============================

                    _db.Entry(targetVariant)
                        .Property(x => x.RowVersion)
                        .OriginalValue = expectedRowVersion;

                    // ==============================
                    // 12. Soft Delete Variant
                    // ==============================

                    targetVariant.IsActive = false;
                    targetVariant.IsDefault = false;
                    targetVariant.IsDeleted = true;

                    // ==============================
                    // 13. Synchronize Product Status
                    // ==============================

                    product.HasVariants =
                        variants.Any(x => x.Id != variantId);

                    // ==============================
                    // 14. Save Changes
                    // ==============================

                    await _db.SaveChangesAsync(ct);

                    await tx.CommitAsync(ct);
                }
            }

            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Variant deletion concurrency conflict. " +
                    "ProductId: {ProductId}, " +
                    "VariantId: {VariantId}, " +
                    "ActorUserId: {ActorUserId}",
                    productId,
                    variantId,
                    actorUserId);

                TempData["ErrorMessage"] =
                    "اطلاعات تنوع تغییر کرده است. " +
                    "صفحه را مجدداً بارگذاری کنید.";

                return Back();
            }

            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "Variant soft deletion database error. " +
                    "ProductId: {ProductId}, " +
                    "VariantId: {VariantId}, " +
                    "ActorUserId: {ActorUserId}",
                    productId,
                    variantId,
                    actorUserId);

                TempData["ErrorMessage"] =
                    "خطا در ذخیره وضعیت حذف تنوع.";

                return Back();
            }

            catch (Exception ex) when (
                ex is not OperationCanceledException)
            {
                _logger.LogError(
                    ex,
                    "Unexpected variant deletion error. " +
                    "ProductId: {ProductId}, " +
                    "VariantId: {VariantId}, " +
                    "ActorUserId: {ActorUserId}",
                    productId,
                    variantId,
                    actorUserId);

                TempData["ErrorMessage"] =
                    "خطای غیرمنتظره هنگام حذف تنوع محصول.";

                return Back();
            }

            // ======================================
            // 15. Structured Logging
            // ======================================

            try
            {
                _logger.LogInformation(
                    "Product variant soft deleted. " +
                    "EventName: {EventName}, " +
                    "ActorUserId: {ActorUserId}, " +
                    "ProductId: {ProductId}, " +
                    "VariantId: {VariantId}, " +
                    "ChangedAtUtc: {ChangedAtUtc}",
                    "ProductVariantSoftDeleted",
                    actorUserId,
                    productId,
                    variantId,
                    DateTime.UtcNow);
            }
            catch
            {
                // Database transaction has already committed.
            }

            TempData["SuccessMessage"] =
                "تنوع محصول با موفقیت حذف منطقی شد.";

            return Back();
        }

        // ==========================================
        // D.14.11.2.2.5.3
        // POST: Restore Product Variant
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
#nullable enable annotations
        public async Task<IActionResult> RestoreVariant(int productId, int variantId, string? rowVersion, CancellationToken ct)
#nullable restore annotations
        {
            IActionResult Back() => RedirectToAction(
                nameof(Index),
                new { id = productId });

            // ======================================
            // 1. Validate Request
            // ======================================

            if (productId <= 0 ||
                ModelState.GetFieldValidationState(nameof(productId)) ==
                Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Invalid)
            {
                return BadRequest("شناسه محصول معتبر نیست.");
            }

            if (!ModelState.IsValid ||
                variantId <= 0 ||
                string.IsNullOrWhiteSpace(rowVersion))
            {
                TempData["ErrorMessage"] =
                    "اطلاعات ارسالی برای بازیابی تنوع معتبر نیست.";

                return Back();
            }

            // ======================================
            // 2. Validate Actor Identity
            // ======================================

            if (!int.TryParse(
                    User.FindFirstValue(ClaimTypes.NameIdentifier),
                    out int actorUserId) ||
                actorUserId <= 0)
            {
                return Forbid();
            }

            // ======================================
            // 3. Validate RowVersion
            // ======================================

            byte[] expectedRowVersion;

            try
            {
                expectedRowVersion =
                    Convert.FromBase64String(rowVersion);

                if (expectedRowVersion.Length != 8)
                {
                    throw new FormatException();
                }
            }
            catch (FormatException)
            {
                TempData["ErrorMessage"] =
                    "نسخه رکورد تنوع معتبر نیست. صفحه را مجدداً بارگذاری کنید.";

                return Back();
            }

            try
            {
                // ==================================
                // 4. Begin Transaction
                // ==================================

                await using (
                    var tx = await _db.Database.BeginTransactionAsync(
                        System.Data.IsolationLevel.Serializable,
                        ct))
                {
                    // ==============================
                    // 5. Load Product
                    // ==============================

                    var product = await _db.Products
                        .IgnoreQueryFilters()
                        .SingleOrDefaultAsync(
                            x => x.Id == productId &&
                                 !x.IsDeleted,
                            ct);

                    if (product == null)
                    {
                        return NotFound();
                    }

                    if (product.IsActive)
                    {
                        TempData["ErrorMessage"] =
                            "قبل از بازیابی تنوع، محصول اصلی را غیرفعال کنید.";

                        return Back();
                    }

                    // ==============================
                    // 6. Load Archived Variant
                    // ==============================

                    var targetVariant = await _db.ProductVariants
                        .IgnoreQueryFilters()
                        .SingleOrDefaultAsync(
                            x => x.Id == variantId &&
                                 x.ProductId == productId,
                            ct);

                    if (targetVariant == null)
                    {
                        return NotFound();
                    }

                    if (!targetVariant.IsDeleted)
                    {
                        TempData["InfoMessage"] =
                            "تنوع انتخاب‌شده در وضعیت حذف‌شده قرار ندارد.";

                        return Back();
                    }

                    // ==============================
                    // 7. Validate RowVersion
                    // ==============================

                    if (targetVariant.RowVersion == null ||
                        !System.Linq.Enumerable.SequenceEqual(
                            targetVariant.RowVersion,
                            expectedRowVersion))
                    {
                        TempData["ErrorMessage"] =
                            "اطلاعات تنوع تغییر کرده است. " +
                            "صفحه را مجدداً بارگذاری کنید.";

                        return Back();
                    }

                    // ==============================
                    // 8. Validate SKU Identity
                    // ==============================

                    if (string.IsNullOrWhiteSpace(
                            targetVariant.SKU) ||
                        targetVariant.SKU.Trim().Length > 100)
                    {
                        TempData["ErrorMessage"] =
                            "شناسه SKU تنوع حذف‌شده معتبر نیست.";

                        return Back();
                    }

                    bool duplicateSku = await _db.ProductVariants
                        .IgnoreQueryFilters()
                        .AsNoTracking()
                        .AnyAsync(x =>
                            x.Id != variantId &&
                            x.SKU == targetVariant.SKU,
                            ct);

                    if (duplicateSku)
                    {
                        TempData["ErrorMessage"] =
                            "شناسه SKU این تنوع با رکورد دیگری تداخل دارد.";

                        return Back();
                    }

                    // ==============================
                    // 9. Load Variant Attributes
                    // ==============================

                    var attributeValues =
                        await _db.VariantAttributeValues
                            .IgnoreQueryFilters()
                            .AsNoTracking()
                            .Where(x =>
                                x.ProductVariantId == variantId &&
                                !x.IsDeleted)
                            .Select(x => new
                            {
                                x.ProductAttributeId,
                                x.ProductAttributeValueId
                            })
                            .ToListAsync(ct);

                    // ==============================
                    // 10. Validate Color & Size
                    // ==============================

                    var requiredAttributes =
                        await _db.ProductAttributes
                            .IgnoreQueryFilters()
                            .AsNoTracking()
                            .Where(x =>
                                (x.Code == "color" ||
                                 x.Code == "size") &&
                                x.IsActive &&
                                !x.IsDeleted &&
                                x.IsVariantAttribute)
                            .Select(x => new
                            {
                                x.Id,
                                x.Code
                            })
                            .ToListAsync(ct);

                    var colorAttribute = requiredAttributes
                        .SingleOrDefault(x => x.Code == "color");

                    var sizeAttribute = requiredAttributes
                        .SingleOrDefault(x => x.Code == "size");

                    if (colorAttribute == null ||
                        sizeAttribute == null)
                    {
                        TempData["ErrorMessage"] =
                            "ساختار ویژگی‌های رنگ و سایز معتبر نیست.";

                        return Back();
                    }

                    var colorValues = attributeValues
                        .Where(x =>
                            x.ProductAttributeId == colorAttribute.Id)
                        .ToList();

                    var sizeValues = attributeValues
                        .Where(x =>
                            x.ProductAttributeId == sizeAttribute.Id)
                        .ToList();

                    if (colorValues.Count != 1 ||
                        sizeValues.Count != 1)
                    {
                        TempData["ErrorMessage"] =
                            "اطلاعات رنگ و سایز تنوع حذف‌شده معتبر نیست.";

                        return Back();
                    }

                    int colorValueId =
                        colorValues[0].ProductAttributeValueId;

                    int sizeValueId =
                        sizeValues[0].ProductAttributeValueId;

                    // ==============================
                    // 11. Validate Attribute Values
                    // ==============================

                    bool validColorValue =
                        await _db.ProductAttributeValues
                            .IgnoreQueryFilters()
                            .AsNoTracking()
                            .AnyAsync(x =>
                                x.Id == colorValueId &&
                                x.ProductAttributeId == colorAttribute.Id &&
                                x.IsActive &&
                                !x.IsDeleted,
                                ct);

                    bool validSizeValue =
                        await _db.ProductAttributeValues
                            .IgnoreQueryFilters()
                            .AsNoTracking()
                            .AnyAsync(x =>
                                x.Id == sizeValueId &&
                                x.ProductAttributeId == sizeAttribute.Id &&
                                x.IsActive &&
                                !x.IsDeleted,
                                ct);

                    if (!validColorValue || !validSizeValue)
                    {
                        TempData["ErrorMessage"] =
                            "مقدار رنگ یا سایز تنوع معتبر یا فعال نیست.";

                        return Back();
                    }

                    // ==============================
                    // 12. Prevent Duplicate Combination
                    // ==============================

                    bool duplicateCombination =
                        await _db.ProductVariants
                            .IgnoreQueryFilters()
                            .AsNoTracking()
                            .Where(x =>
                                x.Id != variantId &&
                                x.ProductId == productId &&
                                !x.IsDeleted)
                            .AnyAsync(x =>

                                x.VariantAttributeValues.Any(a =>
                                    !a.IsDeleted &&
                                    a.ProductAttributeId ==
                                        colorAttribute.Id &&
                                    a.ProductAttributeValueId ==
                                        colorValueId) &&

                                x.VariantAttributeValues.Any(a =>
                                    !a.IsDeleted &&
                                    a.ProductAttributeId ==
                                        sizeAttribute.Id &&
                                    a.ProductAttributeValueId ==
                                        sizeValueId),

                                ct);

                    if (duplicateCombination)
                    {
                        TempData["ErrorMessage"] =
                            "ترکیب رنگ و سایز این تنوع قبلاً برای " +
                            "تنوع دیگری ثبت شده است.";

                        return Back();
                    }

                    // ==============================
                    // 13. Apply Expected RowVersion
                    // ==============================

                    _db.Entry(targetVariant)
                        .Property(x => x.RowVersion)
                        .OriginalValue = expectedRowVersion;

                    // ==============================
                    // 14. Restore Variant
                    // ==============================

                    targetVariant.IsDeleted = false;
                    targetVariant.IsActive = false;
                    targetVariant.IsDefault = false;

                    product.HasVariants = true;

                    // ==============================
                    // 15. Save Changes
                    // ==============================

                    await _db.SaveChangesAsync(ct);

                    await tx.CommitAsync(ct);
                }
            }

            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Variant restore concurrency conflict. " +
                    "ProductId: {ProductId}, " +
                    "VariantId: {VariantId}, " +
                    "ActorUserId: {ActorUserId}",
                    productId,
                    variantId,
                    actorUserId);

                TempData["ErrorMessage"] =
                    "اطلاعات تنوع تغییر کرده است. " +
                    "صفحه را مجدداً بارگذاری کنید.";

                return Back();
            }

            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "Variant restore database error. " +
                    "ProductId: {ProductId}, " +
                    "VariantId: {VariantId}, " +
                    "ActorUserId: {ActorUserId}",
                    productId,
                    variantId,
                    actorUserId);

                TempData["ErrorMessage"] =
                    "خطا در ذخیره اطلاعات بازیابی تنوع.";

                return Back();
            }

            catch (Exception ex) when (
                ex is not OperationCanceledException)
            {
                _logger.LogError(
                    ex,
                    "Unexpected variant restore error. " +
                    "ProductId: {ProductId}, " +
                    "VariantId: {VariantId}, " +
                    "ActorUserId: {ActorUserId}",
                    productId,
                    variantId,
                    actorUserId);

                TempData["ErrorMessage"] =
                    "خطای غیرمنتظره هنگام بازیابی تنوع محصول.";

                return Back();
            }

            // ======================================
            // 16. Structured Logging
            // ======================================

            try
            {
                _logger.LogInformation(
                    "Product variant restored. " +
                    "EventName: {EventName}, " +
                    "ActorUserId: {ActorUserId}, " +
                    "ProductId: {ProductId}, " +
                    "VariantId: {VariantId}, " +
                    "ChangedAtUtc: {ChangedAtUtc}",
                    "ProductVariantRestored",
                    actorUserId,
                    productId,
                    variantId,
                    DateTime.UtcNow);
            }
            catch
            {
                // Database transaction has already committed.
            }

            TempData["SuccessMessage"] =
                "تنوع محصول با موفقیت بازیابی شد و در وضعیت غیرفعال قرار دارد.";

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

        private async Task<bool> EnsureAssignmentAsync(
            int productId, int attributeId, int valueId, CancellationToken ct)
        {
            var existing = await _db.ProductAttributeAssignments.IgnoreQueryFilters()
                .AsNoTracking()
                .SingleOrDefaultAsync(x => x.ProductId == productId &&
                    x.ProductAttributeId == attributeId && x.ProductAttributeValueId == valueId, ct);
            if (existing != null)
                return existing.IsActive && !existing.IsDeleted;
            _db.ProductAttributeAssignments.Add(new ProductAttributeAssignment
            {
                ProductId = productId,
                ProductAttributeId = attributeId,
                ProductAttributeValueId = valueId,
                DisplayOrder = 0,
                IsActive = true,
                IsDeleted = false
            });
            return true;
        }

        // PVM-S02: validate current color/size links before activation.
        // Read-only: do not repair or reactivate archived attributes/assignments.
        private async Task<bool> HasValidActivationAttributesAsync(
            int productId, int variantId, CancellationToken ct)
        {
            var links = await _db.VariantAttributeValues
                .IgnoreQueryFilters().AsNoTracking()
                .Where(x => x.ProductVariantId == variantId && !x.IsDeleted)
                .Select(x => new
                {
                    x.ProductAttributeId,
                    x.ProductAttributeValueId,
                    x.IsActive,
                    AttributeCode = x.ProductAttribute.Code,
                    AttributeValid = x.ProductAttribute.IsActive &&
                        !x.ProductAttribute.IsDeleted && x.ProductAttribute.IsVariantAttribute,
                    ValueValid = x.ProductAttributeValue.IsActive &&
                        !x.ProductAttributeValue.IsDeleted &&
                        x.ProductAttributeValue.ProductAttributeId == x.ProductAttributeId
                }).ToListAsync(ct);

            var colors = links.Where(x => string.Equals(x.AttributeCode, "color",
                StringComparison.OrdinalIgnoreCase)).ToList();
            var sizes = links.Where(x => string.Equals(x.AttributeCode, "size",
                StringComparison.OrdinalIgnoreCase)).ToList();
            if (colors.Count != 1 || sizes.Count != 1)
                return false;

            var color = colors[0];
            var size = sizes[0];
            if (!color.IsActive || !color.AttributeValid || !color.ValueValid ||
                !size.IsActive || !size.AttributeValid || !size.ValueValid)
                return false;

            var validAssignments = await _db.ProductAttributeAssignments
                .IgnoreQueryFilters().AsNoTracking()
                .Where(x => x.ProductId == productId && x.IsActive && !x.IsDeleted &&
                    ((x.ProductAttributeId == color.ProductAttributeId &&
                      x.ProductAttributeValueId == color.ProductAttributeValueId) ||
                     (x.ProductAttributeId == size.ProductAttributeId &&
                      x.ProductAttributeValueId == size.ProductAttributeValueId)))
                .Select(x => new { x.ProductAttributeId, x.ProductAttributeValueId })
                .ToListAsync(ct);
            if (!validAssignments.Any(x => x.ProductAttributeId == color.ProductAttributeId &&
                    x.ProductAttributeValueId == color.ProductAttributeValueId) ||
                !validAssignments.Any(x => x.ProductAttributeId == size.ProductAttributeId &&
                    x.ProductAttributeValueId == size.ProductAttributeValueId))
                return false;

            return !await _db.ProductVariants.IgnoreQueryFilters().AsNoTracking()
                .Where(x => x.ProductId == productId && x.Id != variantId && !x.IsDeleted)
                .AnyAsync(x => x.VariantAttributeValues.Any(a => !a.IsDeleted &&
                    a.ProductAttributeId == color.ProductAttributeId &&
                    a.ProductAttributeValueId == color.ProductAttributeValueId) &&
                    x.VariantAttributeValues.Any(a => !a.IsDeleted &&
                    a.ProductAttributeId == size.ProductAttributeId &&
                    a.ProductAttributeValueId == size.ProductAttributeValueId), ct);
        }

        // ==========================================
        // D.14.11.2.2.6.7.1
        // Active Inventory Reservation Protection
        // ==========================================

        private async Task<bool> HasActiveVariantReservationsAsync(
            int variantId,
            CancellationToken ct)
        {
            return await _db.InventoryReservations
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AnyAsync(x =>
                    x.WarehouseInventory.ProductVariantId == variantId &&
                    x.Status == InventoryReservationStatus.Active,
                    ct);
        }
    }
}
