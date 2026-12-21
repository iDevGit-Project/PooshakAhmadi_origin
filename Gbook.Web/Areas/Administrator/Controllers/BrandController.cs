using Gbook.Domain.Context;
using Gbook.Domain.Entities;
using Gbook.Domain.Interfaces;
using Gbook.Infrastructure.DbTools;
using Gbook.Web.Areas.Administrator.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Gbook.Web.Areas.Administrator.Controllers
{
    [Area("Administrator")]
    [Authorize]
    [AutoValidateAntiforgeryToken]
    public class BrandController : AdminBaseController
    {
        private readonly IUnitOfWork _unitOfWork;

        private readonly ApplicationDbContext _context;


        public BrandController(
            IUnitOfWork unitOfWork,
            ApplicationDbContext context)
        {
            _unitOfWork = unitOfWork;

            _context = context;
        }


        // ==========================================
        // D.14.9-B.1.3.2.1
        // Brand Management Index
        // ==========================================

        [HttpGet]
        [Authorize(Policy = Permissions.Brands.View)]
        public async Task<IActionResult> Index()
        {
            int trashCount = await _context.Brands

                .IgnoreQueryFilters()

                .CountAsync(b => b.IsDeleted);


            ViewBag.TrashCount = trashCount;


            return View();
        }


        // ==========================================
        // D.14.9-B.1.3.2.2
        // Secure Brand Data Loading
        // ==========================================

        [HttpGet]
        [Authorize(Policy = Permissions.Brands.View)]
        public async Task<IActionResult> LoadBrands()
        {
            try
            {
                var brands = await _context.Brands

                    .AsNoTracking()

                    .Where(b => !b.IsDeleted)

                    .OrderBy(b => b.DisplayOrder)

                    .ThenBy(b => b.Title)

                    .ThenBy(b => b.Id)

                    .Select(b => new
                    {
                        b.Id,

                        b.Title,

                        b.IsActive
                    })

                    .ToListAsync();


                int trashCount = await _context.Brands

                    .IgnoreQueryFilters()

                    .CountAsync(b => b.IsDeleted);


                return Json(new
                {
                    data = brands,

                    trashCount
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(

                    "Brand LoadBrands failed: {0}",

                    ex
                );


                return StatusCode(500, new
                {
                    message =
                        "خطایی هنگام دریافت اطلاعات برندها رخ داد."
                });
            }
        }


        // ==========================================
        // D.14.9-B.1.3.2.3
        // Secure Brand Form Loading
        // ==========================================

        [HttpGet]

        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]

        [Authorize(Policy = Permissions.Brands.AddOrEdit)]
        public async Task<IActionResult> AddOrEdit(int id = 0)
        {
            const string viewPath =

                "~/Areas/Administrator/Views/Brand/_BrandForm.cshtml";


            // ======================================
            // 1. Validate Brand Identifier
            // ======================================

            if (!ModelState.IsValid || id < 0)
            {
                return BadRequest(

                    "شناسه برند معتبر نیست."
                );
            }


            // ======================================
            // 2. Create New Brand Form
            // ======================================

            if (id == 0)
            {
                return PartialView(

                    viewPath,

                    new BrandViewModel
                    {
                        IsActive = true
                    }
                );
            }


            try
            {
                // ==================================
                // 3. Load Existing Non-Deleted Brand
                // ==================================

                var brand = await _context.Brands

                    .AsNoTracking()

                    .FirstOrDefaultAsync(b =>

                        b.Id == id &&

                        !b.IsDeleted
                    );


                if (brand == null)
                {
                    return NotFound(

                        "برند موردنظر یافت نشد یا در زباله‌دان قرار دارد."
                    );
                }


                // ==================================
                // 4. Map Entity To Form Model
                // ==================================

                var viewModel = new BrandViewModel
                {
                    Id = brand.Id,

                    Title = brand.Title,

                    IsActive = brand.IsActive
                };


                return PartialView(

                    viewPath,

                    viewModel
                );
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(

                    "Brand form loading failed. BrandId: {0}. Error: {1}",

                    id,

                    ex
                );


                return StatusCode(

                    500,

                    "خطایی هنگام بارگذاری فرم برند رخ داد."
                );
            }
        }


        // ==========================================
        // D.14.9-B.1.3.2.4
        // Secure Brand Create And Update
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Brands.AddOrEdit)]
        public async Task<IActionResult> AddOrEdit(
            BrandViewModel model)
        {
            // ======================================
            // 1. Validate Submitted Model
            // ======================================

            if (!ModelState.IsValid)
            {
                return Json(new
                {
                    success = false,

                    message =
                        "اطلاعات واردشده نامعتبر است. لطفاً فرم را بررسی کنید."
                });
            }


            string normalizedTitle =

                model.Title?.Trim() ?? string.Empty;


            if (string.IsNullOrWhiteSpace(normalizedTitle) ||
                normalizedTitle.Length > 200 ||
                model.Id < 0)
            {
                return Json(new
                {
                    success = false,

                    message =
                        "عنوان یا شناسه برند معتبر نیست."
                });
            }


            try
            {
                var repository =

                    _unitOfWork.Repository<Brand>();


#nullable enable annotations
                Brand? existingBrand = null;
#nullable restore annotations


                // ==================================
                // 2. Load Existing Brand
                // ==================================

                if (model.Id > 0)
                {
                    existingBrand = await _context.Brands

                        .FirstOrDefaultAsync(b =>

                            b.Id == model.Id &&

                            !b.IsDeleted
                        );


                    if (existingBrand == null)
                    {
                        return Json(new
                        {
                            success = false,

                            message =
                                "برند موردنظر یافت نشد یا در زباله‌دان قرار دارد."
                        });
                    }
                }


                // ==================================
                // 3. Check Duplicate Brand Title
                // Include Deleted Records
                // ==================================

                var duplicateBrand = await _context.Brands

                    .IgnoreQueryFilters()

                    .AsNoTracking()

                    .Where(b =>

                        b.Id != model.Id &&

                        b.Title.Trim() == normalizedTitle
                    )

                    .Select(b => new
                    {
                        b.Id,

                        b.IsDeleted
                    })

                    .FirstOrDefaultAsync();


                if (duplicateBrand != null)
                {
                    return Json(new
                    {
                        success = false,

                        message = duplicateBrand.IsDeleted

                            ? "برندی با این عنوان در زباله‌دان وجود دارد. لطفاً همان برند را بازیابی کنید."

                            : "برندی با این عنوان قبلاً در سامانه ثبت شده است."
                    });
                }


                // ==================================
                // 4. Create New Brand
                // ==================================

                if (model.Id == 0)
                {
                    var newBrand = new Brand
                    {
                        Title = normalizedTitle,

                        IsActive = model.IsActive,

                        IsDeleted = false
                    };


                    await repository.AddAsync(newBrand);


                    await _unitOfWork.SaveChangesAsync();


                    // Preserve existing response contract.

                    return Json(new
                    {
                        success = true,

                        message =
                            "برند جدید با موفقیت ثبت شد.",

                        id = newBrand.Id,

                        text = newBrand.Title,

                        isActive = newBrand.IsActive
                    });
                }


                // ==================================
                // 5. Protect Existing Brand
                // ==================================

                if (existingBrand == null)
                {
                    return Json(new
                    {
                        success = false,

                        message =
                            "برند موردنظر یافت نشد."
                    });
                }


                // ==================================
                // 6. Protect Publication Permission
                // ==================================

                if (existingBrand.IsActive != model.IsActive)
                {
                    var authorizationService =

                        HttpContext.RequestServices

                            .GetRequiredService<IAuthorizationService>();


                    var authorizationResult =

                        await authorizationService.AuthorizeAsync(

                            User,

                            Permissions.Brands.ToggleStatus
                        );


                    if (!authorizationResult.Succeeded)
                    {
                        return Json(new
                        {
                            success = false,

                            message =
                                "شما مجوز تغییر وضعیت فعالیت برند را ندارید."
                        });
                    }


                    // ==============================
                    // Prevent Deactivation Of Brand
                    // With Active Products
                    // ==============================

                    if (!model.IsActive)
                    {
                        bool hasActiveProducts =

                            await HasActiveProductsAsync(

                                existingBrand.Id
                            );


                        if (hasActiveProducts)
                        {
                            return Json(new
                            {
                                success = false,

                                message =
                                    "امکان غیرفعال‌سازی برند وجود ندارد؛ " +

                                    "یک یا چند محصول فعال به این برند وابسته هستند."
                            });
                        }
                    }
                }


                // ==================================
                // 7. Update Allowed Brand Properties
                // ==================================

                existingBrand.Title = normalizedTitle;

                existingBrand.IsActive = model.IsActive;


                repository.Update(existingBrand);


                await _unitOfWork.SaveChangesAsync();


                // ==================================
                // 8. Return Standard Response
                // ==================================

                return Json(new
                {
                    success = true,

                    message =
                        "اطلاعات برند با موفقیت ویرایش شد.",

                    id = existingBrand.Id,

                    text = existingBrand.Title,

                    isActive = existingBrand.IsActive
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(

                    "Brand AddOrEdit failed. BrandId: {0}. Error: {1}",

                    model.Id,

                    ex
                );


                return Json(new
                {
                    success = false,

                    message =
                        "خطایی هنگام ذخیره اطلاعات برند رخ داد. " +

                        "لطفاً وضعیت اطلاعات را بررسی کنید."
                });
            }
        }


        // ==========================================
        // D.14.9-B.1.3.2.5
        // Secure Brand Status Management
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Brands.ToggleStatus)]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            if (!ModelState.IsValid || id <= 0)
            {
                return Json(new
                {
                    success = false,

                    message =
                        "شناسه برند معتبر نیست."
                });
            }


            try
            {
                var brand = await _context.Brands

                    .FirstOrDefaultAsync(b =>

                        b.Id == id &&

                        !b.IsDeleted
                    );


                if (brand == null)
                {
                    return Json(new
                    {
                        success = false,

                        message =
                            "برند موردنظر یافت نشد یا در زباله‌دان قرار دارد."
                    });
                }


                bool newStatus = !brand.IsActive;


                // ==================================
                // Protect Active Product Relations
                // ==================================

                if (!newStatus)
                {
                    bool hasActiveProducts =

                        await HasActiveProductsAsync(id);


                    if (hasActiveProducts)
                    {
                        return Json(new
                        {
                            success = false,

                            isActive = brand.IsActive,

                            message =
                                "امکان غیرفعال‌سازی این برند وجود ندارد؛ " +

                                "محصولات فعال به آن وابسته هستند."
                        });
                    }
                }


                brand.IsActive = newStatus;


                _unitOfWork.Repository<Brand>()

                    .Update(brand);


                await _unitOfWork.SaveChangesAsync();


                return Json(new
                {
                    success = true,

                    isActive = brand.IsActive,

                    message = brand.IsActive

                        ? "برند با موفقیت فعال شد."

                        : "برند با موفقیت غیرفعال شد."
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(

                    "Brand ToggleStatus failed. BrandId: {0}. Error: {1}",

                    id,

                    ex
                );


                return Json(new
                {
                    success = false,

                    message =
                        "خطایی هنگام تغییر وضعیت برند رخ داد."
                });
            }
        }


        // ==========================================
        // D.14.9-B.1.3.2.6
        // Secure Brand Soft Delete
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Brands.Delete)]
        public async Task<IActionResult> Delete(int id)
        {
            if (!ModelState.IsValid || id <= 0)
            {
                return Json(new
                {
                    success = false,

                    message =
                        "شناسه برند معتبر نیست."
                });
            }


            try
            {
                var brand = await _context.Brands

                    .IgnoreQueryFilters()

                    .FirstOrDefaultAsync(b => b.Id == id);


                if (brand == null)
                {
                    return Json(new
                    {
                        success = false,

                        message =
                            "برند موردنظر یافت نشد."
                    });
                }


                if (brand.IsDeleted)
                {
                    return Json(new
                    {
                        success = false,

                        message =
                            "این برند قبلاً به زباله‌دان منتقل شده است."
                    });
                }


                // ==================================
                // Protect Existing Product Relations
                // ==================================

                bool hasRelatedProducts = await _context

                    .Set<Product>()

                    .IgnoreQueryFilters()

                    .AnyAsync(p =>

                        p.BrandId == id &&

                        !p.IsDeleted
                    );


                if (hasRelatedProducts)
                {
                    return Json(new
                    {
                        success = false,

                        message =
                            "امکان انتقال این برند به زباله‌دان وجود ندارد؛ " +

                            "یک یا چند محصول حذف‌نشده به آن وابسته هستند."
                    });
                }


                // ==================================
                // Apply Soft Delete Policy
                // ==================================

                brand.IsDeleted = true;

                brand.IsActive = false;


                _unitOfWork.Repository<Brand>()

                    .Update(brand);


                await _unitOfWork.SaveChangesAsync();


                return Json(new
                {
                    success = true,

                    message =
                        "برند با موفقیت به زباله‌دان منتقل شد."
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(

                    "Brand Soft Delete failed. BrandId: {0}. Error: {1}",

                    id,

                    ex
                );


                return Json(new
                {
                    success = false,

                    message =
                        "خطایی هنگام انتقال برند به زباله‌دان رخ داد."
                });
            }
        }


        // ==========================================
        // D.14.9-B.1.3.2.7
        // Secure Brand Trash Loading
        // ==========================================

        [HttpGet]

        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]

        [Authorize(Policy = Permissions.Brands.View)]
        public async Task<IActionResult> GetDeletedBrands()
        {
            try
            {
                var deletedBrands = await _context.Brands

                    .IgnoreQueryFilters()

                    .AsNoTracking()

                    .Where(b => b.IsDeleted)

                    .OrderBy(b => b.Title)

                    .ThenBy(b => b.Id)

                    .Select(b => new
                    {
                        id = b.Id,

                        title = b.Title
                    })

                    .ToListAsync();


                return Json(deletedBrands);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(

                    "Brand GetDeletedBrands failed: {0}",

                    ex
                );


                return StatusCode(500, new
                {
                    message =
                        "خطایی هنگام دریافت اطلاعات زباله‌دان رخ داد."
                });
            }
        }


        // ==========================================
        // D.14.9-B.1.3.2.8
        // Authoritative Trash Count
        // ==========================================

        [HttpGet]

        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]

        [Authorize(Policy = Permissions.Brands.View)]
        public async Task<IActionResult> GetDeletedCount()
        {
            var count = await _context.Brands

                .IgnoreQueryFilters()

                .CountAsync(b => b.IsDeleted);


            return Json(new
            {
                count
            });
        }


        // ==========================================
        // D.14.9-B.1.3.2.9
        // Secure Brand Restoration
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Brands.Restore)]
        public async Task<IActionResult> Restore(int id)
        {
            if (!ModelState.IsValid || id <= 0)
            {
                return Json(new
                {
                    success = false,

                    message =
                        "شناسه برند معتبر نیست."
                });
            }


            try
            {
                var brand = await _context.Brands

                    .IgnoreQueryFilters()

                    .FirstOrDefaultAsync(b => b.Id == id);


                if (brand == null)
                {
                    return Json(new
                    {
                        success = false,

                        message =
                            "برند موردنظر یافت نشد."
                    });
                }


                if (!brand.IsDeleted)
                {
                    return Json(new
                    {
                        success = false,

                        message =
                            "این برند در زباله‌دان قرار ندارد."
                    });
                }


                string normalizedTitle =

                    brand.Title?.Trim() ?? string.Empty;


                if (string.IsNullOrWhiteSpace(normalizedTitle))
                {
                    return Json(new
                    {
                        success = false,

                        message =
                            "عنوان برند معتبر نیست و امکان بازیابی وجود ندارد."
                    });
                }


                // ==================================
                // Protect Against Duplicate Titles
                // ==================================

                bool hasDuplicate = await _context.Brands

                    .IgnoreQueryFilters()

                    .AnyAsync(b =>

                        b.Id != id &&

                        !b.IsDeleted &&

                        b.Title.Trim() == normalizedTitle
                    );


                if (hasDuplicate)
                {
                    return Json(new
                    {
                        success = false,

                        message =
                            "برند دیگری با این عنوان در سامانه وجود دارد؛ " +

                            "امکان بازیابی این رکورد وجود ندارد."
                    });
                }


                // ==================================
                // Restore Without Auto Activation
                // ==================================

                brand.IsDeleted = false;

                brand.IsActive = false;


                _unitOfWork.Repository<Brand>()

                    .Update(brand);


                await _unitOfWork.SaveChangesAsync();


                return Json(new
                {
                    success = true,

                    isActive = false,

                    message =
                        "برند با موفقیت بازیابی شد و در وضعیت غیرفعال قرار گرفت."
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(

                    "Brand Restore failed. BrandId: {0}. Error: {1}",

                    id,

                    ex
                );


                return Json(new
                {
                    success = false,

                    message =
                        "خطایی هنگام بازیابی برند رخ داد."
                });
            }
        }


        // ==========================================
        // D.14.9-B.1.3.2.10
        // Brand Business Rule Helpers
        // ==========================================

        private async Task<bool> HasActiveProductsAsync(int brandId)
        {
            return await _context

                .Set<Product>()

                .IgnoreQueryFilters()

                .AnyAsync(p =>

                    p.BrandId == brandId &&

                    !p.IsDeleted &&

                    p.IsActive
                );
        }


        // ==========================================
        // Permanent Deletion Disabled
        // ==========================================

        // No HardDelete endpoint is implemented.
        //
        // Brand records and their product
        // relationships must be preserved.
    }
}