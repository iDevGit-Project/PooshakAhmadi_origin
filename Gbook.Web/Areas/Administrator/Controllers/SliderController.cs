using Gbook.Domain.Entities;
using Gbook.Domain.Interfaces;
using Gbook.Infrastructure.DbTools;
using Gbook.Web.Areas.Administrator.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Domain.Entities;

namespace Gbook.Web.Areas.Administrator.Controllers
{
    [Area("Administrator")]
    [Authorize]
    public class SliderController : AdminBaseController
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IFileService _fileService;

        public SliderController(IUnitOfWork unitOfWork, IFileService fileService)
        {
            _unitOfWork = unitOfWork;
            _fileService = fileService;
        }

        // 1. نمایش صفحه اصلی
        [HttpGet]
        [Authorize(Policy = Permissions.Sliders.View)]
        public async Task<IActionResult> Index()
        {
            int trashCount = await _unitOfWork.Repository<Slider>()
                                              .GetQueryable()
                                              .IgnoreQueryFilters()
                                              .CountAsync(x => x.IsDeleted);

            ViewBag.TrashCount = trashCount;

            return View();
        }

        [HttpGet]
        [Authorize(Policy = Permissions.Sliders.AddOrEdit)]
        public async Task<IActionResult> AddOrEdit(int id = 0)
        {
            if (id == 0)
            {
                // حالت ایجاد: بازگرداندن یک مدل خالی
                return PartialView("_AddOrEdit", new SliderFormViewModel());
            }
            else
            {
                // حالت ویرایش: دریافت اطلاعات اسلایدر و پر کردن مدل
                var slider = await _unitOfWork.Repository<Slider>().GetByIdAsync(id);
                if (slider == null)
                {
                    return NotFound("اسلایدر مورد نظر یافت نشد.");
                }

                var model = new SliderFormViewModel
                {
                    Id = slider.Id,
                    LinkUrl = slider.LinkUrl,
                    SortOrder = slider.SortOrder,
                    IsActive = slider.IsActive,
                    CurrentImageUrl = slider.ImageUrl
                };

                return PartialView("_AddOrEdit", model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Sliders.AddOrEdit)]
        public async Task<IActionResult> AddOrEdit(SliderFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                // بازگرداندن PartialView به همراه پیام‌های خطای Validation
                return PartialView("_AddOrEdit", model);
            }

            try
            {
                var repository = _unitOfWork.Repository<Slider>();
                string newImageUrl = model.CurrentImageUrl;

                // بررسی و آپلود تصویر جدید
                if (model.ImageFile != null)
                {
                    if (!string.IsNullOrEmpty(model.CurrentImageUrl))
                    {
                        _fileService.DeleteFile(model.CurrentImageUrl);
                    }
                    newImageUrl = await _fileService.UploadFileAsync(model.ImageFile, "sliders");
                }

                // افزودن اسلایدر جدید
                if (model.Id == 0)
                {
                    var newSlider = new Slider
                    {
                        LinkUrl = model.LinkUrl,
                        SortOrder = model.SortOrder,
                        IsActive = model.IsActive,
                        ImageUrl = newImageUrl
                    };
                    await repository.AddAsync(newSlider);
                    await _unitOfWork.SaveChangesAsync();

                    return Json(new { success = true, message = "اسلایدر جدید با موفقیت ثبت شد." });
                }
                // ویرایش اسلایدر موجود
                else
                {
                    var sliderToUpdate = await repository.GetByIdAsync(model.Id);
                    if (sliderToUpdate == null)
                    {
                        return Json(new { success = false, message = "اسلایدر مورد نظر یافت نشد." });
                    }

                    sliderToUpdate.LinkUrl = model.LinkUrl;
                    sliderToUpdate.SortOrder = model.SortOrder;
                    sliderToUpdate.IsActive = model.IsActive;
                    sliderToUpdate.ImageUrl = newImageUrl;

                    repository.Update(sliderToUpdate);
                    await _unitOfWork.SaveChangesAsync();

                    return Json(new { success = true, message = "اسلایدر با موفقیت ویرایش شد." });
                }
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "خطایی در هنگام ذخیره‌سازی رخ داد. لطفاً مجدداً تلاش کنید." });
            }
        }

        [HttpPost]
        [Authorize(Policy = Permissions.Sliders.View)]
        public async Task<IActionResult> LoadData()
        {
            var sliders = await _unitOfWork.Repository<Slider>().GetAllAsync();

            // فقط نمایش رکوردهایی که در زباله‌دان نیستند
            var data = sliders.Where(s => !s.IsDeleted).OrderBy(s => s.SortOrder).Select(s => new
            {
                s.Id,
                s.ImageUrl,
                s.LinkUrl,
                s.SortOrder,
                s.IsActive
            });

            return Json(new { data = data });
        }

        [HttpPost]
        [Authorize(Policy = Permissions.Sliders.AddOrEdit)]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            try
            {
                var repository = _unitOfWork.Repository<Slider>();
                var slider = await repository.GetByIdAsync(id);

                if (slider == null)
                {
                    return Json(new { success = false, message = "اسلایدر مورد نظر یافت نشد." });
                }

                // تغییر وضعیت فعال/غیرفعال
                slider.IsActive = !slider.IsActive;

                repository.Update(slider);
                await _unitOfWork.SaveChangesAsync();

                string statusMessage = slider.IsActive ? "اسلایدر با موفقیت فعال شد." : "اسلایدر با موفقیت غیرفعال شد.";
                return Json(new { success = true, message = statusMessage });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "خطایی در تغییر وضعیت اسلایدر رخ داد." });
            }
        }

        [HttpPost]
        [Authorize(Policy = Permissions.Sliders.Delete)]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var repository = _unitOfWork.Repository<Slider>();
                var slider = await repository.GetByIdAsync(id);

                if (slider == null)
                {
                    return Json(new { success = false, message = "اسلایدر مورد نظر یافت نشد." });
                }

                // انتقال به زباله‌دان (Soft Delete)
                slider.IsDeleted = true;
                slider.IsActive = false; // غیرفعال کردن هنگام انتقال به زباله‌دان

                repository.Update(slider);
                await _unitOfWork.SaveChangesAsync();

                return Json(new { success = true, message = "اسلایدر به زباله‌دان منتقل شد." });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "خطایی در زمان انتقال به زباله‌دان رخ داد." });
            }
        }

        #region Trash / Recycle Bin

        [HttpGet]
        [Authorize(Policy = Permissions.Sliders.View)]
        public async Task<IActionResult> LoadTrashModal()
        {
            var data = await _unitOfWork.Repository<Slider>()
                .GetQueryable()
                .IgnoreQueryFilters()
                .Where(s => s.IsDeleted)
                .OrderBy(s => s.SortOrder)
                .ToListAsync();

            return PartialView("_TrashSliderList", data);
        }

        [HttpPost]
        [Authorize(Policy = Permissions.Sliders.Restore)]
        public async Task<IActionResult> Restore(int id)
        {
            try
            {
                var slider = await _unitOfWork.Repository<Slider>()
                    .GetQueryable()
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(s => s.Id == id);

                if (slider == null)
                {
                    return Json(new { success = false, message = "اسلایدر مورد نظر یافت نشد." });
                }

                // خروج از زباله‌دان
                slider.IsDeleted = false;

                // فعال‌سازی خودکار (نام این پراپرتی را با مدل خود تطبیق دهید، مثلا IsActive یا Status)
                slider.IsActive = true;

                _unitOfWork.Repository<Slider>().Update(slider);
                await _unitOfWork.SaveChangesAsync();

                return Json(new { success = true, message = "اسلایدر با موفقیت بازیابی و فعال شد." });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "خطایی در بازیابی اطلاعات رخ داد." });
            }
        }

        [HttpPost]
        [Authorize(Policy = Permissions.Sliders.Delete)]
        public async Task<IActionResult> HardDelete(int id)
        {
            try
            {
                var repository = _unitOfWork.Repository<Slider>();

                // استفاده از IgnoreQueryFilters برای پیدا کردن رکوردی که IsDeleted = true است
                var slider = await repository.GetQueryable()
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(s => s.Id == id);

                if (slider == null)
                    return Json(new { success = false, message = "اسلایدر مورد نظر یافت نشد." });

                // حذف فیزیکی فایل تصویر
                if (!string.IsNullOrWhiteSpace(slider.ImageUrl))
                {
                    _fileService.DeleteFile(slider.ImageUrl);
                }

                // حذف فیزیکی از دیتابیس
                repository.Delete(slider);
                await _unitOfWork.SaveChangesAsync(); // یا CompleteAsync بستگی به پیاده‌سازی شما دارد

                return Json(new { success = true, message = "اسلایدر برای همیشه حذف شد." });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "خطایی در حذف دائمی اسلایدر رخ داد." });
            }
        }

        #endregion
    }
}
