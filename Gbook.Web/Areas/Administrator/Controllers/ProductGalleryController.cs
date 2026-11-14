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
            catch (Exception ex)
            {
                // لاگ کردن خطا در صورت وجود سرویس لاگر
                return StatusCode(500, "خطای داخلی سرور رخ داده است.");
            }
        }

        [HttpPost]
        [Authorize(Policy = Permissions.ProductGalleries.AddImage)]
        public async Task<IActionResult> AddImage(int productId, IFormFile file)
        {
            if (file == null || file.Length == 0)
                return Json(new { success = false, message = "لطفاً تصویر را انتخاب کنید." });

            try
            {
                // ۱. محاسبه حجم فایل (تبدیل بایت به کیلوبایت یا مگابایت)
                string fileSizeStr;
                double sizeInBytes = file.Length;
                if (sizeInBytes >= 1048576) // بزرگتر مساوی 1 مگابایت
                {
                    fileSizeStr = Math.Round(sizeInBytes / 1048576, 2) + " MB";
                }
                else
                {
                    fileSizeStr = Math.Round(sizeInBytes / 1024, 2) + " KB";
                }

                // ۲. دریافت تصاویر فعلی محصول برای محاسبه ترتیب نمایش و تصویر اصلی
                // نکته: متد GetAllAsync یا معادل آن را بر اساس پیاده‌سازی Repository خود تنظیم کنید
                var existingImages = await _unitOfWork.Repository<ProductImage>()
                    .GetAllAsync(x => x.ProductId == productId);

                // محاسبه ترتیب نمایش بعدی (اگر عکسی نیست، 1، در غیر این صورت بزرگترین عدد + 1)
                int nextDisplayOrder = existingImages.Any() ? existingImages.Max(i => i.DisplayOrder) + 1 : 1;

                // اگر این اولین عکسی است که آپلود می‌شود، آن را به عنوان تصویر اصلی در نظر بگیر
                bool isFirstImage = !existingImages.Any();

                // ۳. آپلود فایل و دریافت آدرس
                var imageUrl = await _fileService.UploadFileAsync(file, "gallery");

                // ۴. ایجاد نمونه جدید با تمام فیلدها
                var galleryImg = new ProductImage
                {
                    ProductId = productId,
                    ImageUrl = imageUrl,
                    ImageName = file.FileName,
                    FileSize = fileSizeStr,           // پر کردن حجم فایل
                    DisplayOrder = nextDisplayOrder,  // پر کردن ترتیب نمایش
                    IsMain = isFirstImage             // تنظیم وضعیت تصویر اصلی
                };

                await _unitOfWork.Repository<ProductImage>().AddAsync(galleryImg);
                await _unitOfWork.SaveChangesAsync();

                return Json(new { success = true, message = "تصویر با موفقیت آپلود شد." });
            }
            catch (Exception ex)
            {
                // پیشنهاد: ثبت لاگ خطا در اینجا (مثلاً _logger.LogError)
                return Json(new { success = false, message = "خطایی در آپلود و ذخیره تصویر رخ داد." });
            }
        }

        [HttpPost]
        [Authorize(Policy = Permissions.ProductGalleries.DeleteImage)]
        public async Task<IActionResult> DeleteImage(int id)
        {
            try
            {
                var image = await _unitOfWork.Repository<ProductImage>().GetByIdAsync(id);
                if (image == null)
                {
                    return Json(new { success = false, message = "تصویر یافت نشد." });
                }

                // ۱. حذف فایل از هارد دیسک
                if (!string.IsNullOrWhiteSpace(image.ImageUrl))
                {
                    try
                    {
                        _fileService.DeleteFile(image.ImageUrl);
                    }
                    catch
                    {
                        // در صورت نیاز به لاگ، اینجا ثبت شود تا مانع پاک شدن رکورد دیتابیس نگردد
                    }
                }

                // ۲. حذف کامل (Hard Delete) از دیتابیس
                _unitOfWork.Repository<ProductImage>().HardDelete(image);
                await _unitOfWork.SaveChangesAsync();

                return Json(new { success = true, message = "تصویر با موفقیت برای همیشه حذف شد." });
            }
            catch (Exception ex)
            {
                // در محیط پروداکشن بهتر است ex.Message مستقیما به کاربر نمایش داده نشود و لاگ شود
                return Json(new { success = false, message = "خطایی در حذف تصویر رخ داد: " + ex.Message });
            }
        }

        [HttpPost]
        [Authorize(Policy = Permissions.ProductGalleries.DeleteSelectedImages)]
        public async Task<IActionResult> DeleteSelectedImages([FromBody] List<int> ids)
        {
            if (ids == null || !ids.Any())
            {
                return Json(new { success = false, message = "هیچ تصویری انتخاب نشده است." });
            }

            try
            {
                // دریافت تمامی تصاویری که شناسه آن‌ها در لیست ارسالی وجود دارد
                var imagesToDelete = await _unitOfWork.Repository<ProductImage>()
                    .GetAllAsync(img => ids.Contains(img.Id));

                if (imagesToDelete == null || !imagesToDelete.Any())
                {
                    return Json(new { success = false, message = "تصاویر درخواستی برای حذف یافت نشدند." });
                }

                foreach (var image in imagesToDelete)
                {
                    // ۱. تلاش برای حذف فایل فیزیکی
                    if (!string.IsNullOrWhiteSpace(image.ImageUrl))
                    {
                        try
                        {
                            _fileService.DeleteFile(image.ImageUrl);
                        }
                        catch
                        {
                            // نادیده گرفتن خطای حذف فایل فیزیکی برای ادامه فرآیند دیتابیس
                        }
                    }

                    // ۲. ثبت وضعیت حذف در کانتکست
                    _unitOfWork.Repository<ProductImage>().HardDelete(image);
                }

                // ۳. اعمال تغییرات در دیتابیس به صورت یکجا
                await _unitOfWork.SaveChangesAsync();

                // بررسی اینکه آیا همه شناسه‌های درخواستی پیدا و حذف شدند یا فقط بخشی از آن‌ها
                if (imagesToDelete.Count() < ids.Count)
                {
                    return Json(new { success = true, message = "برخی تصاویر از قبل حذف شده بودند، مابقی با موفقیت حذف شدند." });
                }

                return Json(new { success = true, message = "تمامی تصاویر انتخاب شده با موفقیت حذف شدند." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "خطایی در عملیات حذف گروهی رخ داد: " + ex.Message });
            }
        }

        [HttpPost]
        [Authorize(Policy = Permissions.ProductGalleries.SetMainImage)]
        public async Task<IActionResult> SetMainImage(int id)
        {
            try
            {
                // فرض بر این است که ریپازیتوری مربوط به گالری در UnitOfWork شما با نامی مشابه ProductGalleries در دسترس است
                var repository = _unitOfWork.Repository<ProductImage>(); // یا _unitOfWork.GetRepository<ProductGallery>()

                // ۱. پیدا کردن تصویر مورد نظر
                var targetImage = await repository.GetByIdAsync(id);

                if (targetImage == null)
                {
                    return Json(new { success = false, message = "تصویر مورد نظر یافت نشد." });
                }

                if (targetImage.IsMain)
                {
                    return Json(new { success = true, message = "این تصویر از قبل به عنوان کاور تنظیم شده است." });
                }

                // ۲. پیدا کردن سایر تصاویر محصول که در حال حاضر کاور هستند
                var otherMainImages = await repository.FindAsync(
                    predicate: x => x.ProductId == targetImage.ProductId && x.Id != id && x.IsMain == true,
                    includeString: null, // اضافه کردن این خط برای رفع ابهام کامپایلر
                    disableTracking: false
                );

                // ۳. تغییر وضعیت سایر تصاویر
                foreach (var img in otherMainImages)
                {
                    img.IsMain = false;
                    repository.Update(img); // فراخوانی متد Update که در اینترفیس شما تعریف شده است
                }

                // ۴. تغییر وضعیت تصویر انتخابی به کاور
                targetImage.IsMain = true;
                repository.Update(targetImage);

                // ۵. ذخیره تغییرات
                await _unitOfWork.SaveChangesAsync(); // یا SaveChangesAsync() بر اساس نامگذاری UnitOfWork شما

                return Json(new { success = true, message = "تصویر با موفقیت به عنوان کاور محصول تنظیم شد." });
            }
            catch (Exception ex)
            {
                // _logger.LogError(ex, "Error in SetMainImage");
                return Json(new { success = false, message = "خطایی در ثبت اطلاعات رخ داد." });
            }
        }

    }
}
