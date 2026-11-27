using Gbook.Domain.Context;
using Gbook.Domain.Entities;
using Gbook.Domain.Interfaces;
using Gbook.Infrastructure.DbTools;
using Gbook.Web.Areas.Administrator.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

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

        [Authorize(Policy = Permissions.Products.Index)]
        public async Task<IActionResult> Index()
        {
            try
            {
                var products = await _unitOfWork.Repository<Product>().GetAllAsync(
                    filter: p => p.IsDeleted == false,
                    includeProperties: "Category,SpecialOffer,Brand"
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

                return View(model);
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "در بارگذاری لیست محصولات خطایی رخ داد. لطفاً مجدداً تلاش کنید.";
                return View(new List<ProductListViewModel>());
            }
        }

        [HttpGet]
        [Authorize(Policy = Permissions.Products.Index)]
        public async Task<IActionResult> LoadTable()
        {
            var products = await _unitOfWork.Repository<Product>().GetAllAsync(
                filter: p => p.IsDeleted == false,
                includeProperties: "Category,SpecialOffer,Brand"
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

            return PartialView("_ProductList", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Products.ToggleStatus)]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            try
            {
                var product = await _unitOfWork.Repository<Product>().GetByIdAsync(id);
                if (product == null)
                {
                    return Json(new { success = false, message = "محصول مورد نظر یافت نشد." });
                }

                product.IsActive = !product.IsActive;

                _unitOfWork.Repository<Product>().Update(product);
                await _unitOfWork.SaveChangesAsync();

                string statusMessage = product.IsActive ? "محصول با موفقیت فعال شد." : "محصول با موفقیت غیرفعال شد.";
                return Json(new { success = true, message = statusMessage });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "در تغییر وضعیت محصول خطایی رخ داد." });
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

            if (model.Price <= 0)
                ModelState.AddModelError(nameof(model.Price), "قیمت پایه محصول باید بیشتر از صفر باشد.");

            if (model.DiscountedPrice.HasValue &&
                (model.DiscountedPrice.Value <= 0 || model.DiscountedPrice.Value >= model.Price))
                ModelState.AddModelError(nameof(model.DiscountedPrice), "قیمت تخفیف‌خورده باید مثبت و کمتر از قیمت پایه باشد.");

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
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Products.Edit)]
        public async Task<IActionResult> Edit(ProductFormViewModel model)
        {
            ModelState.Remove("Categories");
            ModelState.Remove("ImageFile");
            ModelState.Remove("CurrentImageUrl");

            if (!ModelState.IsValid)
            {
                await PopulateDropdownsAsync(model);
                var brands = await _unitOfWork.Repository<Brand>().GetAllAsync(b => b.IsActive == true);
                ViewBag.Brands = new SelectList(brands, "Id", "Title", model.BrandId);
                return View(model);
            }

            var product = await _unitOfWork.Repository<Product>().GetAsync(
                filter: p => p.Id == model.Id
            );

            if (product == null)
                return NotFound();

            product.Title = model.Title;
            product.Slug = model.Slug;
            product.Description = model.Description;
            product.ShortDescription = model.ShortDescription;
            product.TableOfContents = model.TableOfContents;
            product.Price = model.Price;
            product.DiscountedPrice = model.DiscountedPrice;
            product.Stock = model.Stock;
            product.IsActive = model.IsActive;
            product.CategoryId = model.CategoryId;
            product.BrandId = model.BrandId;

            if (model.ImageFile != null)
            {
                if (!string.IsNullOrEmpty(product.ImageUrl))
                {
                    _fileService.DeleteFile(product.ImageUrl);
                }
                product.ImageUrl = await _fileService.UploadFileAsync(model.ImageFile, "products");
            }

            _unitOfWork.Repository<Product>().Update(product);
            await _unitOfWork.SaveChangesAsync();

            TempData["SuccessMessage"] = "ویرایش محصول انجام شد.";
            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // اصلاح: عملیات انتقال به زباله‌دان (Soft Delete)
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Products.Delete)]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _unitOfWork.Repository<Product>().GetByIdAsync(id);
            if (product == null)
                return Json(new { success = false, message = "محصول مورد نظر یافت نشد." });

            product.IsDeleted = true;

            _unitOfWork.Repository<Product>().Update(product);
            await _unitOfWork.SaveChangesAsync();

            return Json(new { success = true, message = "محصول حذف شده به زباله‌دان منتقل شد." });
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
            catch (Exception ex)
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
            catch (Exception ex)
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
            try
            {
                // پیدا کردن محصول در دیتابیس حتی اگر فیلتر سراسری دارد
                var product = await _unitOfWork.Repository<Product>().GetByIdAsync(id, ignoreQueryFilters: true);

                if (product == null)
                    return Json(new { success = false, message = "محصول مورد نظر یافت نشد." });

                product.IsDeleted = false;
                product.IsActive = true;

                _unitOfWork.Repository<Product>().Update(product);
                await _unitOfWork.SaveChangesAsync();

                return Json(new { success = true, message = "محصول با موفقیت بازیابی شد." });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "در بازیابی محصول خطایی رخ داد." });
            }
        }

        // ==========================================
        // اصلاح: پیدا کردن رکورد برای حذف فیزیکی (تغییر مهم)
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Products.HardDelete)]
        public async Task<IActionResult> HardDelete(int id)
        {
            try
            {
                // پیدا کردن محصولِ حذف شده برای پاک کردن دائمی آن
                var product = await _unitOfWork.Repository<Product>().GetByIdAsync(id, ignoreQueryFilters: true);

                if (product == null)
                    return Json(new { success = false, message = "محصول مورد نظر یافت نشد." });

                if (!string.IsNullOrEmpty(product.ImageUrl))
                {
                    _fileService.DeleteFile(product.ImageUrl);
                }

                if (product.IsDigital && !string.IsNullOrEmpty(product.FileUrl))
                {
                    _fileService.DeleteFile(product.FileUrl);
                }

                _unitOfWork.Repository<Product>().HardDelete(product); // تغییر به متد جدید
                await _unitOfWork.SaveChangesAsync();

                return Json(new { success = true, message = "محصول برای همیشه حذف شد." });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "امکان حذف دائمی این محصول وجود ندارد زیرا وابستگی‌های دیگری دارد." });
            }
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
            var product = await _unitOfWork.Repository<Product>().GetByIdAsync(model.ProductId);
            if (product == null) return Json(new { success = false, message = "محصول یافت نشد." });

            product.Description = model.ReviewDescription;

            _unitOfWork.Repository<Product>().Update(product);
            await _unitOfWork.SaveChangesAsync();

            return Json(new { success = true, message = "توضیحات با موفقیت ثبت شد." });
        }

    }
}
