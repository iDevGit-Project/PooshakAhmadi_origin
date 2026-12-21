using Gbook.Domain.Entities;
using Gbook.Domain.Interfaces;
using Gbook.Infrastructure.DbTools;
using Gbook.Web.Areas.Administrator.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gbook.Web.Areas.Administrator.Controllers
{
    [Area("Administrator")]
    [Authorize]
    public class ProductGalleryController : AdminBaseController
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IFileService _fileService;

        public ProductGalleryController(IUnitOfWork unitOfWork, IFileService fileService)
        {
            _unitOfWork = unitOfWork;
            _fileService = fileService;
        }

        [HttpGet]
        [Authorize(Policy = Permissions.ProductGalleries.View)]
        public async Task<IActionResult> Index(int id)
        {
            try
            {
                var product = await _unitOfWork.Repository<Product>().GetByIdAsync(id);
                if (product == null)
                {
                    return NotFound();
                }

                // تغییر در این بخش: اضافه شدن شرط !img.IsDeleted
                var images = await _unitOfWork.Repository<ProductImage>()
                    .GetAllAsync(img => img.ProductId == id && !img.IsDeleted);

                var viewModel = new ProductGalleryViewModel
                {
                    ProductId = product.Id,
                    ProductName = product.Title,
                    GalleryImages = images ?? new List<ProductImage>()
                };

                return View(viewModel);
            }
            catch (Exception)
            {
                // لاگ کردن خطا در صورت وجود سرویس لاگر
                return StatusCode(500, "خطای داخلی سرور رخ داده است.");
            }
        }

        // ==========================================
        // D.14.9-A.2.2.3
        // Secure Product Gallery Image Upload
        // Prevent Orphan Files
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.ProductGalleries.AddImage)]
        public async Task<IActionResult> AddImage(int productId, IFormFile file)
        {
            // ======================================
            // 1. Validate Request
            // ======================================

            if (productId <= 0)
            {
                return Json(new
                {
                    success = false,
                    message = "شناسه محصول معتبر نیست."
                });
            }

            if (file == null || file.Length == 0)
            {
                return Json(new
                {
                    success = false,
                    message = "لطفاً تصویر موردنظر را انتخاب کنید."
                });
            }

            // مسیر تصویر جدید برای پاک‌سازی
            // در صورت شکست ذخیره‌سازی

#nullable enable annotations
            string? newImagePath = null;
#nullable restore annotations

            try
            {
                // ======================================
                // 2. Validate Product
                // ======================================

                var product = await _unitOfWork
                    .Repository<Product>()
                    .GetByIdAsync(productId);

                if (product == null || product.IsDeleted)
                {
                    return Json(new
                    {
                        success = false,
                        message =
                            "محصول موردنظر یافت نشد یا حذف شده است."
                    });
                }

                // ======================================
                // 3. Calculate File Size
                // ======================================

                string fileSizeStr;

                double sizeInBytes = file.Length;

                if (sizeInBytes >= 1048576)
                {
                    fileSizeStr =
                        Math.Round(sizeInBytes / 1048576, 2)
                        + " MB";
                }
                else
                {
                    fileSizeStr =
                        Math.Round(sizeInBytes / 1024, 2)
                        + " KB";
                }

                // ======================================
                // 4. Load Active Gallery Images
                // ======================================

                var repository =
                    _unitOfWork.Repository<ProductImage>();

                var existingImages = await repository.GetAllAsync(
                    x => x.ProductId == productId &&
                         !x.IsDeleted
                );

                int nextDisplayOrder =
                    existingImages.Any()
                        ? existingImages.Max(x => x.DisplayOrder) + 1
                        : 1;

                bool isFirstImage = !existingImages.Any();

                // ======================================
                // 5. Upload Image
                // ======================================

                // FileService validates:
                //
                // - File extension
                // - File size
                // - Image signature
                // - Upload destination
                //
                // The returned path is relative.

                newImagePath = await _fileService.UploadFileAsync(
                    file,
                    "gallery"
                );

                // ======================================
                // 6. Prepare Gallery Record
                // ======================================

                var galleryImage = new ProductImage
                {
                    ProductId = productId,

                    ImageUrl = newImagePath,

                    ImageName = file.FileName,

                    FileSize = fileSizeStr,

                    DisplayOrder = nextDisplayOrder,

                    IsMain = isFirstImage,

                    IsDeleted = false
                };

                // ======================================
                // 7. Save Database Record
                // ======================================

                await repository.AddAsync(galleryImage);

                await _unitOfWork.SaveChangesAsync();

                // ======================================
                // 8. Return Success
                // ======================================

                return Json(new
                {
                    success = true,
                    message = "تصویر با موفقیت به گالری محصول اضافه شد."
                });
            }
            catch (Exception)
            {
                // ======================================
                // 9. Cleanup Uploaded File
                // ======================================

                // اگر فایل جدید آپلود شده باشد،
                // اما ثبت اطلاعات در دیتابیس شکست بخورد،
                // فایل جدید پاک‌سازی می‌شود.

                if (!string.IsNullOrWhiteSpace(newImagePath))
                {
                    try
                    {
                        _fileService.DeleteFile(newImagePath);
                    }
                    catch
                    {
                        // خطای پاک‌سازی نباید
                        // خطای اصلی را پنهان کند.
                    }
                }

                return Json(new
                {
                    success = false,
                    message =
                        "افزودن تصویر به گالری انجام نشد. " +
                        "لطفاً فایل انتخاب‌شده را بررسی کرده " +
                        "و مجدداً تلاش کنید."
                });
            }
        }

        // ==========================================
        // D.14.9-A.2.2.1
        // Safe Product Gallery Image Deletion
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.ProductGalleries.DeleteImage)]
        public async Task<IActionResult> DeleteImage(int id)
        {
            // ======================================
            // 1. Validate Image ID
            // ======================================

            if (id <= 0)
            {
                return Json(new
                {
                    success = false,
                    message = "شناسه تصویر معتبر نیست."
                });
            }

            // ======================================
            // 2. Load Gallery Image
            // ======================================

            ProductImage image;

            try
            {
                image = await _unitOfWork
                    .Repository<ProductImage>()
                    .GetByIdAsync(id);
            }
            catch (Exception)
            {
                return Json(new
                {
                    success = false,
                    message = "خطایی در دریافت اطلاعات تصویر رخ داد."
                });
            }

            if (image == null)
            {
                return Json(new
                {
                    success = false,
                    message = "تصویر موردنظر یافت نشد."
                });
            }

            // ==========================================
            // D.14.9-A.2.2.5-B.1
            // Protect Main Gallery Image
            // ==========================================

            if (image.IsDeleted)
            {
                return Json(new
                {
                    success = false,
                    message = "این تصویر قبلاً حذف شده است."
                });
            }

            if (image.IsMain)
            {
                return Json(new
                {
                    success = false,
                    message =
                        "این تصویر به‌عنوان تصویر اصلی گالری انتخاب شده است. " +
                        "ابتدا تصویر دیگری را به‌عنوان کاور انتخاب کنید."
                });
            }

            // ======================================
            // 3. Preserve Physical File Path
            // ======================================

            string oldImagePath = image.ImageUrl;

            // ======================================
            // 4. Delete Database Record First
            // ======================================

            try
            {
                // D.14.9-A.2.2.1
                // Logical deletion of product gallery image

                image.IsDeleted = true;

                _unitOfWork
                    .Repository<ProductImage>()
                    .Update(image);

                await _unitOfWork.SaveChangesAsync();
            }
            catch (Exception)
            {
                // فایل فیزیکی در این مرحله
                // هنوز حذف نشده است.
                //
                // بنابراین اگر ذخیره دیتابیس
                // شکست بخورد، تصویر قبلی
                // همچنان روی سرور باقی می‌ماند.

                return Json(new
                {
                    success = false,
                    message =
                        "حذف تصویر از پایگاه داده انجام نشد. " +
                        "فایل تصویر از سرور حذف نشده است."
                });
            }

            // ======================================
            // 6. Return Success
            // ======================================

            return Json(new
            {
                success = true,
                message = "تصویر با موفقیت از گالری حذف شد."
            });
        }

        // ==========================================
        // D.14.9-A.2.2.2
        // Safe Bulk Delete - Product Gallery
        // Logical Deletion / Preserve Physical Files
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.ProductGalleries.DeleteSelectedImages)]
        public async Task<IActionResult> DeleteSelectedImages([FromBody] List<int> ids)
        {
            // ======================================
            // 1. Validate Request
            // ======================================

            if (ids == null || ids.Count == 0)
            {
                return Json(new
                {
                    success = false,
                    message = "هیچ تصویری برای حذف انتخاب نشده است."
                });
            }

            // حذف شناسه‌های تکراری و نامعتبر
            var validIds = ids
                .Where(id => id > 0)
                .Distinct()
                .ToList();

            if (validIds.Count == 0)
            {
                return Json(new
                {
                    success = false,
                    message = "شناسه تصاویر انتخاب‌شده معتبر نیست."
                });
            }

            try
            {
                // ======================================
                // 2. Load Existing Gallery Images
                // ======================================

                var repository =
                    _unitOfWork.Repository<ProductImage>();

                var imagesToDelete = await repository.GetAllAsync(
                    img => validIds.Contains(img.Id) &&
                           !img.IsDeleted
                );

                if (imagesToDelete == null ||
                    !imagesToDelete.Any())
                {
                    return Json(new
                    {
                        success = false,
                        message =
                            "هیچ تصویر فعالی برای حذف یافت نشد."
                    });
                }

                // ==========================================
                // D.14.9-A.2.2.5-B.1
                // Protect Main Image During Bulk Deletion
                // ==========================================

                bool containsMainImage =
                    imagesToDelete.Any(image => image.IsMain);

                if (containsMainImage)
                {
                    return Json(new
                    {
                        success = false,
                        message =
                            "در میان تصاویر انتخاب‌شده، تصویر اصلی گالری وجود دارد. " +
                            "ابتدا تصویر اصلی دیگری تعیین کرده و سپس عملیات حذف گروهی را انجام دهید."
                    });
                }

                // ======================================
                // 3. Logical Deletion
                // ======================================

                // IMPORTANT:
                //
                // Do not call HardDelete.
                // Do not delete physical image files.
                //
                // Gallery images must follow
                // the project's Soft Delete policy.

                int deletedCount = 0;

                foreach (var image in imagesToDelete)
                {
                    image.IsDeleted = true;

                    repository.Update(image);

                    deletedCount++;
                }

                // ======================================
                // 4. Save Changes
                // ======================================

                await _unitOfWork.SaveChangesAsync();

                // ======================================
                // 5. Return Result
                // ======================================

                int notDeletedCount =
                    validIds.Count - deletedCount;

                if (notDeletedCount > 0)
                {
                    return Json(new
                    {
                        success = true,
                        message =
                            $"{deletedCount} تصویر با موفقیت حذف منطقی شد. " +
                            $"{notDeletedCount} تصویر یافت نشد یا قبلاً حذف شده بود."
                    });
                }

                return Json(new
                {
                    success = true,
                    message =
                        $"{deletedCount} تصویر با موفقیت از گالری حذف شد."
                });
            }
            catch (Exception)
            {
                return Json(new
                {
                    success = false,
                    message =
                        "خطایی هنگام حذف گروهی تصاویر رخ داد. " +
                        "لطفاً مجدداً تلاش کنید."
                });
            }
        }

        // ==========================================
        // D.14.9-A.2.2.4
        // Product Gallery - Set Main Image
        // Protect Soft-Deleted Images
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.ProductGalleries.SetMainImage)]
        public async Task<IActionResult> SetMainImage(int id)
        {
            // ======================================
            // 1. Validate Image ID
            // ======================================

            if (id <= 0)
            {
                return Json(new
                {
                    success = false,
                    message = "شناسه تصویر معتبر نیست."
                });
            }

            try
            {
                // ======================================
                // 2. Load Target Image
                // ======================================

                var repository =
                    _unitOfWork.Repository<ProductImage>();

                var targetImage =
                    await repository.GetByIdAsync(id);

                if (targetImage == null ||
                    targetImage.IsDeleted)
                {
                    return Json(new
                    {
                        success = false,
                        message =
                            "تصویر موردنظر یافت نشد یا قبلاً حذف شده است."
                    });
                }

                // ======================================
                // 3. Validate Parent Product
                // ======================================

                var product = await _unitOfWork
                    .Repository<Product>()
                    .GetByIdAsync(targetImage.ProductId);

                if (product == null || product.IsDeleted)
                {
                    return Json(new
                    {
                        success = false,
                        message =
                            "محصول مرتبط با این تصویر یافت نشد یا حذف شده است."
                    });
                }

                // ======================================
                // 4. Load Current Main Images
                // ======================================

                var otherMainImages =
                    await repository.GetAllAsync(
                        x =>
                            x.ProductId == targetImage.ProductId &&
                            x.Id != targetImage.Id &&
                            x.IsMain &&
                            !x.IsDeleted
                    );

                // ======================================
                // 5. Check Current State
                // ======================================

                if (targetImage.IsMain &&
                    !otherMainImages.Any())
                {
                    return Json(new
                    {
                        success = true,
                        message =
                            "این تصویر از قبل به‌عنوان تصویر اصلی تنظیم شده است."
                    });
                }

                // ======================================
                // 6. Remove Previous Main Status
                // ======================================

                foreach (var image in otherMainImages)
                {
                    image.IsMain = false;

                    repository.Update(image);
                }

                // ======================================
                // 7. Set New Main Image
                // ======================================

                targetImage.IsMain = true;

                repository.Update(targetImage);

                // ======================================
                // 8. Save Changes
                // ======================================

                await _unitOfWork.SaveChangesAsync();

                // ======================================
                // 9. Return Success
                // ======================================

                return Json(new
                {
                    success = true,
                    message =
                        "تصویر با موفقیت به‌عنوان تصویر اصلی گالری تنظیم شد."
                });
            }
            catch (Exception)
            {
                return Json(new
                {
                    success = false,
                    message =
                        "خطایی هنگام تعیین تصویر اصلی گالری رخ داد."
                });
            }
        }

    }
}
