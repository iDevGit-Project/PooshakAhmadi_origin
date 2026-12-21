using Gbook.Domain.Context;
using Gbook.Domain.Entities;
using Gbook.Domain.Interfaces;
using Gbook.Infrastructure.DbTools;
using Gbook.Web.Areas.Administrator.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Domain.Entities;
using PooshakAhmadi.Domain.Enums;

namespace Gbook.Web.Areas.Administrator.Controllers
{
    [Area("Administrator")]
    [Authorize]
    public class ProductController : AdminBaseController
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ApplicationDbContext _context;
        private readonly IFileService _fileService;

        public ProductController(IUnitOfWork unitOfWork, IFileService fileService, ApplicationDbContext context)
        {
            _unitOfWork = unitOfWork;
            _fileService = fileService;
            _context = context;
        }

        [HttpGet]
        [Authorize(Policy = Permissions.Products.Index)]
        public async Task<IActionResult> Index()
        {
            try
            {
                var model = await LoadProductListAsync();

                return View(model);
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] =
                    "در بارگذاری لیست محصولات خطایی رخ داد. " +
                    "لطفاً مجدداً تلاش کنید.";

                return View(
                    new List<ProductListViewModel>());
            }
        }

        [HttpGet]
        [Authorize(Policy = Permissions.Products.Index)]
        [Authorize(Policy = Permissions.Products.LoadTable)]
        public async Task<IActionResult> LoadTable()
        {
            var model = await LoadProductListAsync();

            return PartialView(
                "_ProductList",
                model);
        }

        private async Task<List<ProductListViewModel>> LoadProductListAsync()
        {
            // ======================================
            // 1. Load Existing Products
            // ======================================

            var products = await _unitOfWork
                .Repository<Product>()
                .GetAllAsync(
                    filter: p => p.IsDeleted == false,
                    includeProperties: "Category,SpecialOffer,Brand"
                );


            // ======================================
            // 2. Prepare Product List
            // ======================================

            var model = products
                .Select(p => new ProductListViewModel
                {
                    Id = p.Id,

                    Title = p.Title,

                    CategoryName = p.Category?.Name,

                    BrandName = p.Brand?.Title,

                    IsDigital = p.IsDigital,

                    ImageUrl = p.ImageUrl,

                    Price = p.Price,

                    // Legacy stock is preserved.
                    Stock = p.Stock,

                    IsActive = p.IsActive,

                    HasSpecialOffer =
                        p.SpecialOffer != null,

                    HasVariants = p.HasVariants,

                    CentralStock = null,

                    CentralReservedStock = null,

                    CentralAvailableStock = null
                })
                .ToList();


            // ======================================
            // 3. Identify Products With Variants
            // ======================================

            var productIds = model
                .Where(x =>
                    !x.IsDigital &&
                    x.HasVariants)
                .Select(x => x.Id)
                .ToList();


            if (productIds.Count == 0)
            {
                return model;
            }


            // ======================================
            // 4. Load Central Warehouse Inventory
            // ======================================

            // موجودی مرکزی را یک‌بار و به‌صورت
            // گروهی برای تمام محصولات دریافت می‌کنیم.
            //
            // این گزارش مدیریتی است؛ بنابراین
            // محصولات و SKUهای منتشرنشده نیز
            // در گزارش موجودی فیزیکی لحاظ می‌شوند.
            //
            // رکوردهای حذف‌شده محاسبه نمی‌شوند.

            var inventoryTotals = await _context
                .WarehouseInventories
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(x =>
                    !x.IsDeleted &&

                    !x.Warehouse.IsDeleted &&

                    !x.ProductVariant.IsDeleted &&

                    !x.ProductVariant.Product.IsDeleted &&

                    productIds.Contains(
                        x.ProductVariant.ProductId))
                .GroupBy(x =>
                    x.ProductVariant.ProductId)
                .Select(g => new
                {
                    ProductId = g.Key,

                    TotalStock =
                        g.Sum(x => (long)x.Stock),

                    TotalReservedStock =
                        g.Sum(x => (long)x.ReservedStock)
                })
                .ToListAsync();


            // ======================================
            // 5. Create Inventory Lookup
            // ======================================

            var inventoryLookup = inventoryTotals
                .ToDictionary(
                    x => x.ProductId,
                    x => new
                    {
                        x.TotalStock,
                        x.TotalReservedStock,

                        TotalAvailableStock =
                            x.TotalStock -
                            x.TotalReservedStock
                    });


            // ======================================
            // 6. Apply Inventory To ViewModel
            // ======================================

            foreach (var product in model)
            {
                if (product.IsDigital ||
                    !product.HasVariants)
                {
                    continue;
                }

                if (!inventoryLookup.TryGetValue(
                        product.Id,
                        out var inventory))
                {
                    // محصول دارای تنوع است، اما هنوز
                    // رکورد موجودی مرکزی ندارد.

                    product.CentralStock = null;

                    product.CentralReservedStock = null;

                    product.CentralAvailableStock = null;

                    continue;
                }

                // ViewModel uses int.
                // Prevent silent overflow.

                product.CentralStock = checked(
                    (int)inventory.TotalStock);

                product.CentralReservedStock = checked(
                    (int)inventory.TotalReservedStock);

                product.CentralAvailableStock = checked(
                    (int)inventory.TotalAvailableStock);
            }


            // ======================================
            // 7. Return Final Product List
            // ======================================

            return model;
        }

        // ==========================================
        // D.14.8.1-B
        // Product Publication Validation
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Products.ToggleStatus)]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            if (id <= 0 || !ModelState.IsValid)
                return Json(new { success = false, message = "شناسه محصول معتبر نیست." });

            try
            {
                // D.14.11.2.2.7 — SKU Concurrency Protection
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        System.Data.IsolationLevel.Serializable);

                // ======================================
                // 1. Load Product
                // ======================================

                var product = await _context.Set<Product>()
                    .AsTracking()
                    .SingleOrDefaultAsync(x => x.Id == id);

                if (product == null || product.IsDeleted)
                {
                    return Json(new
                    {
                        success = false,
                        message = "محصول مورد نظر یافت نشد."
                    });
                }


                // ======================================
                // 2. Deactivate Product
                // ======================================

                // غیرفعال‌سازی نیازی به بررسی
                // شرایط انتشار یا موجودی ندارد.

                if (product.IsActive)
                {
                    product.IsActive = false;

                    await _context.SaveChangesAsync();

                    await transaction.CommitAsync();

                    return Json(new
                    {
                        success = true,
                        message = "محصول با موفقیت غیرفعال شد."
                    });
                }


                // ======================================
                // 3. Validate Product Information
                // ======================================

                if (string.IsNullOrWhiteSpace(product.Title))
                {
                    return Json(new
                    {
                        success = false,
                        message = "برای فعال‌سازی محصول، عنوان معتبر الزامی است."
                    });
                }

                if (string.IsNullOrWhiteSpace(product.Slug))
                {
                    return Json(new
                    {
                        success = false,
                        message = "برای فعال‌سازی محصول، شناسه آدرس (Slug) الزامی است."
                    });
                }

                if (product.Price <= 0 || product.Price > 9999999999999999.99m ||
                    decimal.Round(product.Price, 2) != product.Price)
                {
                    return Json(new
                    {
                        success = false,
                        message = "برای فعال‌سازی محصول، قیمت پایه باید بیشتر از صفر باشد."
                    });
                }

                if (product.DiscountedPrice.HasValue &&
                    (product.DiscountedPrice.Value <= 0 ||
                     product.DiscountedPrice.Value >= product.Price ||
                     decimal.Round(product.DiscountedPrice.Value, 2) != product.DiscountedPrice.Value))
                {
                    return Json(new
                    {
                        success = false,
                        message = "قیمت تخفیفی باید مثبت، کمتر از قیمت پایه محصول و حداکثر دارای دو رقم اعشار مؤثر باشد."
                    });
                }


                // ======================================
                // 4. Validate Product Image
                // ======================================

                if (string.IsNullOrWhiteSpace(product.ImageUrl))
                {
                    return Json(new
                    {
                        success = false,
                        message = "برای انتشار محصول، ثبت تصویر اصلی الزامی است."
                    });
                }


                // ======================================
                // 5. Validate Category
                // ======================================

                var categoryIsValid = await _context
                    .Set<Category>()
                    .AsNoTracking()
                    .AnyAsync(x =>
                        x.Id == product.CategoryId &&
                        x.IsActive &&
                        !x.IsDeleted &&
                        (
                            !string.IsNullOrEmpty(x.Title) ||
                            !string.IsNullOrEmpty(x.Name)
                        ));

                if (!categoryIsValid)
                {
                    return Json(new
                    {
                        success = false,
                        message = "دسته‌بندی محصول معتبر یا فعال نیست."
                    });
                }


                // ======================================
                // 6. Validate Brand
                // ======================================

                var brandIsValid = await _context
                    .Set<Brand>()
                    .AsNoTracking()
                    .AnyAsync(x =>
                        x.Id == product.BrandId &&
                        x.IsActive &&
                        !x.IsDeleted &&
                        !string.IsNullOrEmpty(x.Title));

                if (!brandIsValid)
                {
                    return Json(new
                    {
                        success = false,
                        message = "برند محصول معتبر یا فعال نیست."
                    });
                }


                // ======================================
                // 7. Validate Digital Product
                // ======================================

                if (product.IsDigital)
                {
                    if (string.IsNullOrWhiteSpace(product.FileUrl))
                    {
                        return Json(new
                        {
                            success = false,
                            message = "برای فعال‌سازی محصول دانلودی، فایل محصول الزامی است."
                        });
                    }
                }


                // ======================================
                // 8. Validate Product Variants
                // ======================================

                if (!product.IsDigital)
                {
                    var variants = await _context.Set<ProductVariant>()
                        .AsNoTracking()
                        .Where(x => x.ProductId == product.Id && !x.IsDeleted)
                        .Select(x => new { x.IsActive, x.IsDefault, x.SKU, x.Price, x.DiscountedPrice })
                        .ToListAsync();

                    if (!product.HasVariants || variants.Count == 0)
                        return Json(new { success = false, message = "برای انتشار محصول فیزیکی، تعریف تنوع معتبر الزامی است." });

                    var activeVariants = variants.Where(x => x.IsActive).ToList();
                    if (activeVariants.Count == 0)
                        return Json(new { success = false, message = "حداقل یک تنوع فعال الزامی است." });

                    if (variants.Count(x => x.IsDefault) != 1 ||
                        !activeVariants.Any(x => x.IsDefault))
                        return Json(new { success = false, message = "محصول باید دقیقاً یک تنوع پیش‌فرض فعال داشته باشد." });

                    if (activeVariants.Any(x => string.IsNullOrWhiteSpace(x.SKU) ||
                        x.SKU.Trim().Length > 100 || x.Price <= 0 ||
                        x.Price > 9999999999999999.99m || decimal.Round(x.Price, 2) != x.Price ||
                        (x.DiscountedPrice.HasValue && (x.DiscountedPrice.Value <= 0 ||
                         x.DiscountedPrice.Value > x.Price ||
                         decimal.Round(x.DiscountedPrice.Value, 2) != x.DiscountedPrice.Value))))
                        return Json(new { success = false, message = "SKU یا قیمت یک یا چند تنوع فعال معتبر نیست." });
                }


                // ======================================
                // 9. Activate Product
                // ======================================

                // موجودی انبار در این مرحله
                // تغییر یا رزرو نمی‌شود.

                product.IsActive = true;

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();


                // ======================================
                // 10. Return Success
                // ======================================

                return Json(new
                {
                    success = true,
                    message = "محصول با موفقیت فعال شد."
                });
            }
            catch (DbUpdateConcurrencyException)
            {
                return Json(new
                {
                    success = false,
                    message = "اطلاعات محصول توسط عملیات دیگری تغییر کرده است. لطفاً صفحه را به‌روزرسانی کنید."
                });
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return Json(new
                {
                    success = false,
                    message =
                        "در تغییر وضعیت محصول خطایی رخ داد. " +
                        "لطفاً مجدداً تلاش کنید."
                });
            }
        }

        // ==========================================
        // D.14.5 - فرم ایجاد محصول (GET)
        // ==========================================
        [HttpGet]
        [Authorize(Policy = Permissions.Products.Create)]
        public async Task<IActionResult> Create()
        {
            try
            {
                await PopulateDropdownsAsync(new ProductFormViewModel());
                return View(new ProductFormViewModel
                {
                    IsActive = false,
                    Stock = 0
                });
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "خطا در بارگذاری اطلاعات فرم ثبت محصول.";
                return RedirectToAction(nameof(Index));
            }
        }

        // ==========================================
        // D.14.5 - ثبت اطلاعات پایه محصول (POST)
        // بدون ایجاد موجودی یا تنوع غیرواقعی
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(104857600)]
        [RequestFormLimits(MultipartBodyLengthLimit = 104857600)]
        [Authorize(Policy = Permissions.Products.Create)]
        public async Task<IActionResult> Create([FromForm] ProductFormViewModel model)
        {
            // مجموعه‌های نمایش فرم، داده ورودی کاربر نیستند.
            ModelState.Remove(nameof(ProductFormViewModel.Categories));
            ModelState.Remove(nameof(ProductFormViewModel.Brands));
            ModelState.Remove(nameof(ProductFormViewModel.SelectedCategoryIds));
            ModelState.Remove(nameof(ProductFormViewModel.CurrentImageUrl));
            ModelState.Remove(nameof(ProductFormViewModel.CurrentFileUrl));

            string title = (model.Title ?? string.Empty).Trim();
            string slug = (model.Slug ?? string.Empty).Trim().ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(title) || title.Length > 300)
                ModelState.AddModelError(nameof(model.Title), "عنوان محصول الزامی است و نباید بیشتر از ۳۰۰ کاراکتر باشد.");

            if (string.IsNullOrWhiteSpace(slug) || slug.Length > 300)
                ModelState.AddModelError(nameof(model.Slug), "شناسه آدرس محصول الزامی است و نباید بیشتر از ۳۰۰ کاراکتر باشد.");

            if (model.Price <= 0 || model.Price > 9999999999999999.99m ||
                decimal.Round(model.Price, 2) != model.Price)
                ModelState.AddModelError(nameof(model.Price), "قیمت پایه محصول باید مثبت، در محدوده مجاز و حداکثر دارای دو رقم اعشار مؤثر باشد.");

            if (model.DiscountedPrice.HasValue &&
                (model.DiscountedPrice.Value <= 0 || model.DiscountedPrice.Value >= model.Price ||
                 decimal.Round(model.DiscountedPrice.Value, 2) != model.DiscountedPrice.Value))
                ModelState.AddModelError(nameof(model.DiscountedPrice), "قیمت تخفیف‌خورده باید مثبت، کمتر از قیمت پایه و حداکثر دارای دو رقم اعشار مؤثر باشد.");

            // موجودی قابل فروش صرفاً توسط CentralInventoryService ثبت می‌شود.
            if (model.Stock != 0)
                ModelState.AddModelError(nameof(model.Stock), "در مرحله ثبت اطلاعات پایه، موجودی را صفر وارد کنید؛ موجودی واقعی پس از ایجاد SKU در انبار ثبت می‌شود.");

            if (model.IsDigital && model.ProductFile == null)
                ModelState.AddModelError(nameof(model.ProductFile), "برای محصول دانلودی، بارگذاری فایل الزامی است.");

            if (model.CategoryId <= 0)
                ModelState.AddModelError(nameof(model.CategoryId), "یک دسته‌بندی معتبر انتخاب کنید.");
            else
            {
                var category = await _unitOfWork.Repository<Category>().GetByIdAsync(model.CategoryId);
                if (category == null || !category.IsActive || category.IsDeleted)
                    ModelState.AddModelError(nameof(model.CategoryId), "دسته‌بندی انتخاب‌شده معتبر یا فعال نیست.");
            }

            if (model.BrandId <= 0)
                ModelState.AddModelError(nameof(model.BrandId), "یک برند معتبر انتخاب کنید.");
            else
            {
                var brand = await _unitOfWork.Repository<Brand>().GetByIdAsync(model.BrandId);
                if (brand == null || !brand.IsActive || brand.IsDeleted)
                    ModelState.AddModelError(nameof(model.BrandId), "برند انتخاب‌شده معتبر یا فعال نیست.");
            }

            if (!string.IsNullOrEmpty(slug))
            {
                var duplicates = await _unitOfWork.Repository<Product>().GetAllAsync(
                    filter: p => p.Slug == slug,
                    ignoreQueryFilters: true);
                if (duplicates.Any())
                    ModelState.AddModelError(nameof(model.Slug), "این Slug قبلاً برای محصول دیگری استفاده شده است.");
            }

            if (!ModelState.IsValid)
            {
                await PopulateDropdownsAsync(model);
                return View(model);
            }

            // محصول جدید تا تکمیل تنوع، قیمت نهایی و موجودی واقعی غیرفعال است.
            var product = new Product
            {
                Title = title,
                Slug = slug,
                CategoryId = model.CategoryId,
                BrandId = model.BrandId,
                IsDigital = model.IsDigital,
                Description = model.Description ?? string.Empty,
                ShortDescription = model.ShortDescription ?? string.Empty,
                TableOfContents = model.TableOfContents ?? string.Empty,
                Price = model.Price,
                DiscountedPrice = model.DiscountedPrice,
                Stock = 0,
                HasVariants = false,
                IsActive = false,
                IsDeleted = false
            };

            // ابتدا اطلاعات ورودی را اعتبارسنجی کرده‌ایم؛ سپس فایل‌ها را بارگذاری می‌کنیم.
            try
            {
                if (model.ImageFile != null && model.ImageFile.Length > 0)
                    product.ImageUrl = await _fileService.UploadFileAsync(model.ImageFile, "products");

                if (model.IsDigital && model.ProductFile != null)
                    product.FileUrl = await _fileService.UploadFileAsync(model.ProductFile, "digital_products");
            }
            catch (InvalidOperationException)
            {
                ModelState.AddModelError(string.Empty, "بارگذاری فایل معتبر نبود. نوع و حجم فایل را بررسی کنید.");
                await PopulateDropdownsAsync(model);
                return View(model);
            }

            await _unitOfWork.Repository<Product>().AddAsync(product);
            await _unitOfWork.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "اطلاعات پایه محصول ثبت شد. محصول تا تکمیل رنگ، سایز، قیمت و موجودی غیرفعال باقی می‌ماند.";

            // مسیر موجود ثبت ویژگی توصیفی حفظ می‌شود.
            return RedirectToAction("ProductProperty", "ProductPropertyValue",
                new { area = "Administrator", id = product.Id });
        }

        // ==========================================
        // 4. فرم ویرایش محصول (GET)
        // ==========================================
        [HttpGet]
        [Authorize(Policy = Permissions.Products.Edit)]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _unitOfWork.Repository<Product>().GetAsync(
                filter: p => p.Id == id
            );

            if (product == null)
                return NotFound();

            var model = new ProductFormViewModel
            {
                Id = product.Id,
                Title = product.Title,
                Slug = product.Slug,
                Description = product.Description,
                ShortDescription = product.ShortDescription,
                TableOfContents = product.TableOfContents,
                Price = product.Price,
                DiscountedPrice = product.DiscountedPrice,
                CurrentImageUrl = product.ImageUrl,
                Stock = product.Stock,
                IsActive = product.IsActive,
                IsDigital = product.IsDigital,
                CategoryId = product.CategoryId,
                BrandId = product.BrandId
            };

            await PopulateDropdownsAsync(model);

            var brands = await _unitOfWork.Repository<Brand>().GetAllAsync(b => b.IsActive == true);
            ViewBag.Brands = new SelectList(brands, "Id", "Title", model.BrandId);

            return View(model);
        }

        // ==========================================
        // 5. عملیات ویرایش محصول (POST)
        // ==========================================
        // ==========================================
        // D.14.8.1-A
        // Edit Product Base Information (POST)
        // Protect Central Inventory And Publication
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Products.Edit)]
        public async Task<IActionResult> Edit(ProductFormViewModel model)
        {
            // ======================================
            // 1. Remove Display-Only Validation
            // ======================================

            ModelState.Remove("Categories");
            ModelState.Remove("ImageFile");
            ModelState.Remove("CurrentImageUrl");

            // ==========================================
            // D.14.8.3-C.1
            // Product Edit - Base Information Validation
            // ==========================================

            // ------------------------------------------
            // 1. Product Title
            // ------------------------------------------

            if (string.IsNullOrWhiteSpace(model.Title) ||
                model.Title.Trim().Length > 300)
            {
                ModelState.AddModelError(
                    nameof(model.Title),
                    "عنوان محصول الزامی است و نباید بیشتر از ۳۰۰ کاراکتر باشد."
                );
            }


            // ------------------------------------------
            // 2. Product Slug
            // ------------------------------------------

            string slug = (model.Slug ?? string.Empty)
                .Trim()
                .ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(slug) ||
                slug.Length > 300)
            {
                ModelState.AddModelError(
                    nameof(model.Slug),
                    "شناسه آدرس محصول الزامی است و نباید بیشتر از ۳۰۰ کاراکتر باشد."
                );
            }
            else
            {
                // بررسی یکتایی Slug در تمامی محصولات،
                // به‌جز محصولی که در حال ویرایش آن هستیم.

                bool slugExists = await _context
                    .Set<Product>()
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .AnyAsync(x =>
                        x.Id != model.Id &&
                        x.Slug == slug);

                if (slugExists)
                {
                    ModelState.AddModelError(
                        nameof(model.Slug),
                        "این شناسه آدرس قبلاً برای محصول دیگری ثبت شده است."
                    );
                }
            }


            // ------------------------------------------
            // 3. Base Price
            // ------------------------------------------

            if (model.Price <= 0 || model.Price > 9999999999999999.99m ||
                decimal.Round(model.Price, 2) != model.Price)
            {
                ModelState.AddModelError(
                    nameof(model.Price),
                    "قیمت پایه محصول باید مثبت، در محدوده مجاز و حداکثر دارای دو رقم اعشار مؤثر باشد."
                );
            }


            // ------------------------------------------
            // 4. Discounted Price
            // ------------------------------------------

            if (model.DiscountedPrice.HasValue)
            {
                if (model.DiscountedPrice.Value <= 0 ||
                    model.DiscountedPrice.Value >= model.Price ||
                    decimal.Round(model.DiscountedPrice.Value, 2) != model.DiscountedPrice.Value)
                {
                    ModelState.AddModelError(
                        nameof(model.DiscountedPrice),
                        "قیمت تخفیفی باید مثبت، کمتر از قیمت پایه محصول و حداکثر دارای دو رقم اعشار مؤثر باشد."
                    );
                }
            }


            // ------------------------------------------
            // 5. Category Validation
            // ------------------------------------------

            bool categoryIsValid = await _context
                .Set<Category>()
                .AsNoTracking()
                .AnyAsync(x =>
                    x.Id == model.CategoryId &&
                    x.IsActive &&
                    !x.IsDeleted);

            if (!categoryIsValid)
            {
                ModelState.AddModelError(
                    nameof(model.CategoryId),
                    "دسته‌بندی انتخاب‌شده معتبر یا فعال نیست."
                );
            }


            // ------------------------------------------
            // 6. Brand Validation
            // ------------------------------------------

            bool brandIsValid = await _context
                .Set<Brand>()
                .AsNoTracking()
                .AnyAsync(x =>
                    x.Id == model.BrandId &&
                    x.IsActive &&
                    !x.IsDeleted);

            if (!brandIsValid)
            {
                ModelState.AddModelError(
                    nameof(model.BrandId),
                    "برند انتخاب‌شده معتبر یا فعال نیست."
                );
            }

            // ======================================
            // 2. Validate Model
            // ======================================

            if (!ModelState.IsValid)
            {
                await PopulateDropdownsAsync(model);

                var brands = await _unitOfWork
                    .Repository<Brand>()
                    .GetAllAsync(b => b.IsActive == true);

                ViewBag.Brands = new SelectList(
                    brands,
                    "Id",
                    "Title",
                    model.BrandId
                );

                return View(model);
            }


            // ======================================
            // 3. Load Existing Product
            // ======================================

            var product = await _unitOfWork
                .Repository<Product>()
                .GetAsync(
                    filter: p => p.Id == model.Id &&
                                 !p.IsDeleted
                );

            if (product == null)
            {
                return NotFound();
            }


            // ======================================
            // 4. Update Base Information
            // ======================================

            product.Title = model.Title;

            product.Slug = slug;

            product.Description = model.Description;

            product.ShortDescription = model.ShortDescription;

            product.TableOfContents = model.TableOfContents;

            product.Price = model.Price;

            product.DiscountedPrice = model.DiscountedPrice;

            product.CategoryId = model.CategoryId;

            product.BrandId = model.BrandId;


            // ======================================
            // 5. Protect Central Inventory
            // ======================================

            // ==========================================
            // D.14.8.3-C.2
            // Safe Product Image Replacement
            // ==========================================

            // ======================================
            // 7. Prepare Image Replacement
            // ======================================

            // مسیر تصویر فعلی محصول در دیتابیس
#nullable enable annotations
            string? oldImagePath = product.ImageUrl;
#nullable restore annotations

            // مسیر تصویر جدید، در صورت بارگذاری موفق
#nullable enable annotations
            string? newImagePath = null;
#nullable restore annotations

            try
            {
                // ======================================
                // 8. Upload New Image
                // ======================================

                if (model.ImageFile != null)
                {
                    // FileService:
                    // - Validates file extension
                    // - Validates file size
                    // - Uploads the file
                    // - Returns its relative path

                    newImagePath = await _fileService.UploadFileAsync(
                        model.ImageFile,
                        "products"
                    );

                    // فقط بعد از بارگذاری موفق،
                    // مسیر تصویر جدید به Entity اختصاص داده می‌شود.

                    product.ImageUrl = newImagePath;
                }

                // ======================================
                // 9. Save Product Changes
                // ======================================

                _unitOfWork
                    .Repository<Product>()
                    .Update(product);

                await _unitOfWork.SaveChangesAsync();
            }
            catch (Exception)
            {
                // ======================================
                // 10. Rollback Uploaded Image
                // ======================================

                // اگر تصویر جدید با موفقیت بارگذاری شده،
                // اما ذخیره اطلاعات شکست خورده باشد،
                // فایل جدید حذف می‌شود.

                if (!string.IsNullOrWhiteSpace(newImagePath))
                {
                    try
                    {
                        _fileService.DeleteFile(newImagePath);
                    }
                    catch
                    {
                        // خطای حذف فایل موقت نباید
                        // خطای اصلی را پنهان کند.
                    }
                }

                // بازیابی مسیر تصویر قبلی در Entity
                product.ImageUrl = oldImagePath;

                // حفظ اطلاعات لازم برای نمایش مجدد فرم
                model.CurrentImageUrl = oldImagePath;

                // نوع محصول باید از اطلاعات واقعی
                // دیتابیس گرفته شود، نه درخواست کاربر.
                model.IsDigital = product.IsDigital;

                ModelState.AddModelError(
                    string.Empty,
                    "ذخیره اطلاعات محصول انجام نشد. تصویر قبلی حفظ شده است. لطفاً مجدداً تلاش کنید."
                );

                await PopulateDropdownsAsync(model);

                var brands = await _unitOfWork
                    .Repository<Brand>()
                    .GetAllAsync(b => b.IsActive == true);

                ViewBag.Brands = new SelectList(
                    brands,
                    "Id",
                    "Title",
                    model.BrandId
                );

                return View(model);
            }


            // ======================================
            // 11. Delete Previous Image
            // ======================================

            // حذف تصویر قبلی فقط پس از موفقیت
            // SaveChangesAsync انجام می‌شود.

            if (!string.IsNullOrWhiteSpace(newImagePath) &&
                !string.IsNullOrWhiteSpace(oldImagePath) &&
                !string.Equals(
                    newImagePath,
                    oldImagePath,
                    StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    _fileService.DeleteFile(oldImagePath);
                }
                catch
                {
                    // اطلاعات محصول قبلاً در دیتابیس
                    // ذخیره شده است.
                    //
                    // خطای حذف تصویر قبلی نباید
                    // باعث نمایش شکست عملیات ذخیره شود.
                    //
                    // فایل قدیمی ممکن است باقی بماند
                    // و بعداً نیازمند پاک‌سازی باشد.
                }
            }


            // ======================================
            // 12. Return Success
            // ======================================

            TempData["SuccessMessage"] =
                "اطلاعات پایه محصول با موفقیت ویرایش شد.";

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // D.14.8.2-C.2
        // Product Soft Delete - Inventory Protection
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Products.Delete)]
        public async Task<IActionResult> Delete(int id)
        {
            if (id <= 0 || !ModelState.IsValid)
                return Json(new { success = false, message = "شناسه محصول معتبر نیست." });

            try
            {
                // D.14.11.2.2.7 — SKU Concurrency Protection
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        System.Data.IsolationLevel.Serializable);

                // ======================================
                // 1. Validate Product
                // ======================================

                var product = await _context.Set<Product>()
                    .AsTracking()
                    .SingleOrDefaultAsync(x => x.Id == id);

                if (product == null || product.IsDeleted)
                {
                    return Json(new
                    {
                        success = false,
                        message = "محصول مورد نظر یافت نشد."
                    });
                }

                // ======================================
                // 2. Check Central Inventory
                // ======================================

                // بررسی موجودی تمام SKUهای محصول
                // در تمام انبارها.
                //
                // IgnoreQueryFilters:
                // جلوگیری از نادیده گرفتن رکوردهای
                // دارای وضعیت غیرفعال یا حذف نرم.
                //
                // برای جلوگیری از حذف اشتباه،
                // موجودی ثبت‌شده در هر انبار بررسی می‌شود.

                var hasStockOrReservation = await _context
                    .WarehouseInventories
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .AnyAsync(x =>
                        x.ProductVariant.ProductId == id &&
                        (
                            x.Stock > 0 ||
                            x.ReservedStock > 0
                        ));

                // ======================================
                // 3. Prevent Unsafe Deletion
                // ======================================

                if (hasStockOrReservation)
                {
                    return Json(new
                    {
                        success = false,
                        message =
                            "امکان حذف این محصول وجود ندارد؛ " +
                            "حداقل یکی از تنوع‌های کالا دارای " +
                            "موجودی یا رزرو ثبت‌شده در انبار است."
                    });
                }

                // ==========================================
                // Protect Active Inventory Reservations
                // ==========================================

                bool hasActiveReservations =
                    await _context.InventoryReservations
                        .IgnoreQueryFilters()
                        .AsNoTracking()
                        .AnyAsync(x =>
                            x.WarehouseInventory.ProductVariant.ProductId == id &&
                            x.Status == InventoryReservationStatus.Active);

                if (hasActiveReservations)
                {
                    return Json(new
                    {
                        success = false,

                        message =
                            "امکان حذف محصول وجود ندارد؛ " +
                            "حداقل یکی از تنوع‌های محصول دارای رزرو فعال است."
                    });
                }

                // ======================================
                // 4. Soft Delete Product
                // ======================================

                product.IsActive = false;
                product.IsDeleted = true;

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                // ======================================
                // 5. Return Success
                // ======================================

                return Json(new
                {
                    success = true,
                    message =
                        "محصول با موفقیت به زباله‌دان منتقل شد."
                });
            }
            catch (DbUpdateConcurrencyException)
            {
                return Json(new
                {
                    success = false,
                    message = "اطلاعات محصول توسط عملیات دیگری تغییر کرده است. لطفاً صفحه را به‌روزرسانی کنید."
                });
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return Json(new
                {
                    success = false,
                    message =
                        "در بررسی یا حذف محصول خطایی رخ داد. " +
                        "لطفاً مجدداً تلاش کنید."
                });
            }
        }


        // ==========================================
        // نمایش صفحه زباله‌دان
        // ==========================================
        [HttpGet]
        [Authorize(Policy = Permissions.Products.Trash)]
        public IActionResult Trash()
        {
            return View();
        }

        // ==========================================
        // اصلاح: خواندن دیتا در زباله‌دان (تغییر مهم)
        // ==========================================
        [HttpGet]
        [Authorize(Policy = Permissions.Products.Trash)]
        public async Task<IActionResult> LoadTrashTable()
        {
            // اعمال ignoreQueryFilters: true برای خواندن محصولات Soft Delete شده
            var products = await _unitOfWork.Repository<Product>().GetAllAsync(
                filter: p => p.IsDeleted == true,
                includeProperties: "Category,SpecialOffer,Brand",
                ignoreQueryFilters: true
            );

            var model = products.Select(p => new ProductListViewModel
            {
                Id = p.Id,
                Title = p.Title,
                CategoryName = p.Category?.Name,
                BrandName = p.Brand?.Title,
                IsDigital = p.IsDigital,
                ImageUrl = p.ImageUrl,
                Price = p.Price,
                Stock = p.Stock,
                IsActive = p.IsActive,
                HasSpecialOffer = p.SpecialOffer != null
            }).ToList();

            return PartialView("_TrashProductList", model);
        }

        // ==========================================
        // اصلاح: دریافت تعداد داده‌های زباله‌دان (تغییر مهم)
        // ==========================================
        [HttpGet]
        [Authorize(Policy = Permissions.Products.GetDeletedCount)]
        public async Task<IActionResult> GetDeletedCount()
        {
            try
            {
                var productRepository = _unitOfWork.Repository<Product>();

                // اعمال ignoreQueryFilters: true
                var deletedProducts = await productRepository.GetAllAsync(
                    filter: p => p.IsDeleted == true,
                    ignoreQueryFilters: true
                );

                var deletedCount = deletedProducts.Count();
                return Json(new { count = deletedCount });
            }
            catch (Exception)
            {
                return Json(new { count = 0 });
            }
        }

        [HttpGet]
        [Authorize(Policy = Permissions.Products.GetDeletedProducts)]
        public async Task<IActionResult> GetDeletedProducts()
        {
            try
            {
                var productRepository = _unitOfWork.Repository<Product>();

                // اعمال ignoreQueryFilters: true برای دسترسی به رکوردهای سافت‌دیلیت شده
                var deletedProducts = await productRepository.GetAllAsync(
                    filter: p => p.IsDeleted == true,
                    ignoreQueryFilters: true
                );

                // انتخاب فیلدهای مورد نیاز و تطبیق با مدل Product شما
                var data = deletedProducts.Select(p => new
                {
                    id = p.Id,
                    title = p.Title,
                    imageName = p.ImageUrl, // اصلاح: استفاده از ImageUrl به جای ImageName
                    sku = ""                // اصلاح: چون فیلد SKU ندارید، یک رشته خالی ارسال می‌کنیم تا خطای JS رخ ندهد
                }).ToList();

                return Json(new { success = true, data = data });
            }
            catch (Exception)
            {
                // در صورت نیاز می‌توانید لاگ‌گیری را اینجا اضافه کنید
                return Json(new { success = false, message = "خطایی در دریافت لیست محصولات رخ داد." });
            }
        }

        // ==========================================
        // اصلاح: پیدا کردن رکورد برای بازیابی (تغییر مهم)
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Products.Restore)]
        public async Task<IActionResult> Restore(int id)
        {
            if (id <= 0 || !ModelState.IsValid)
                return Json(new { success = false, message = "شناسه محصول معتبر نیست." });

            try
            {
                // D.14.11.2.2.7 — SKU Concurrency Protection
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        System.Data.IsolationLevel.Serializable);

                // پیدا کردن محصول در دیتابیس حتی اگر فیلتر سراسری دارد
                var product = await _context.Set<Product>()
                    .IgnoreQueryFilters()
                    .AsTracking()
                    .SingleOrDefaultAsync(x => x.Id == id);

                if (product == null)
                    return Json(new { success = false, message = "محصول مورد نظر یافت نشد." });

                if (!product.IsDeleted)
                    return Json(new { success = false, message = "محصول در زباله‌دان قرار ندارد." });

                product.IsDeleted = false;
                product.IsActive = false;

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                return Json(new { success = true, message = "محصول با موفقیت بازیابی شد." });
            }
            catch (DbUpdateConcurrencyException)
            {
                return Json(new
                {
                    success = false,
                    message = "اطلاعات محصول توسط عملیات دیگری تغییر کرده است. لطفاً صفحه را به‌روزرسانی کنید."
                });
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return Json(new { success = false, message = "در بازیابی محصول خطایی رخ داد." });
            }
        }

        // ==========================================
        // اصلاح: پیدا کردن رکورد برای حذف فیزیکی (تغییر مهم)
        // ==========================================
        // ==========================================
        // D.14.8.2-D.1
        // Hard Delete Protection
        // Demo Phase - Server-Side Restriction
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Products.HardDelete)]
        public IActionResult HardDelete(int id)
        {
            // ======================================
            // 1. Validate Product ID
            // ======================================

            if (id <= 0)
            {
                return Json(new
                {
                    success = false,
                    message = "شناسه محصول معتبر نیست."
                });
            }

            // ======================================
            // 2. Protect Product Dependencies
            // ======================================

            // حذف دائمی محصولات در مرحله دمو
            // غیرفعال است.
            //
            // دلیل:
            // محافظت از SKUها، موجودی مرکزی،
            // تاریخچه گردش انبار و سفارش‌ها.
            //
            // این محدودیت در سمت سرور اعمال
            // می‌شود و به JavaScript وابسته نیست.

            return Json(new
            {
                success = false,
                message =
                    "حذف دائمی محصولات در نسخه فعلی غیرفعال است. " +
                    "برای مدیریت محصولات از حذف نرم و بازیابی استفاده کنید."
            });
        }

        // ==========================================
        // فهرست‌های دسته‌بندی و برند برای Create/Edit
        // ==========================================
        private async Task PopulateDropdownsAsync(ProductFormViewModel model)
        {
            var categories = await _unitOfWork.Repository<Category>()
                .GetAllAsync(c => c.IsActive && !c.IsDeleted);
            ViewBag.Categories = new SelectList(
                categories.OrderBy(c => c.Name), "Id", "Name", model.CategoryId);

            var brands = await _unitOfWork.Repository<Brand>()
                .GetAllAsync(b => b.IsActive && !b.IsDeleted);
            ViewBag.Brands = new SelectList(
                brands.OrderBy(b => b.Title), "Id", "Title", model.BrandId);
        }

        [HttpGet]
        [Authorize(Policy = Permissions.Products.ProductReview)]
        public async Task<IActionResult> ProductReview(int id)
        {
            var product = await _unitOfWork.Repository<Product>().GetByIdAsync(id);
            if (product == null) return NotFound();

            var model = new ProductReviewViewModel
            {
                ProductId = product.Id,
                Title = product.Title,
                ReviewDescription = product.Description // فرض بر این است که نقد و بررسی در فیلد Description ذخیره می‌شود
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Products.ProductReview)]
        public async Task<IActionResult> ProductReview(ProductReviewViewModel model)
        {
            if (model == null || model.ProductId <= 0 || !ModelState.IsValid)
                return Json(new { success = false, message = "اطلاعات نقد و بررسی معتبر نیست." });

            var product = await _unitOfWork.Repository<Product>().GetByIdAsync(model.ProductId);
            if (product == null || product.IsDeleted) return Json(new { success = false, message = "محصول یافت نشد." });

            product.Description = model.ReviewDescription;

            _unitOfWork.Repository<Product>().Update(product);
            await _unitOfWork.SaveChangesAsync();

            return Json(new { success = true, message = "توضیحات با موفقیت ثبت شد." });
        }

    }
}