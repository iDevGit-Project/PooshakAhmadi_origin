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
    [AutoValidateAntiforgeryToken]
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

        // ==========================================
        // D.14.9-A.2.3.8.3.1
        // Secure Slider Form Loading
        // ==========================================

        [HttpGet]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        [Authorize(Policy = Permissions.Sliders.AddOrEdit)]
        public async Task<IActionResult> AddOrEdit(int id = 0)
        {
            // ======================================
            // 1. Validate Slider Identifier
            // ======================================

            if (!ModelState.IsValid || id < 0)
            {
                return BadRequest(
                    "شناسه اسلایدر معتبر نیست."
                );
            }


            // ======================================
            // 2. Create New Slider Form
            // ======================================

            if (id == 0)
            {
                return PartialView(
                    "_AddOrEdit",
                    new SliderFormViewModel()
                );
            }


            try
            {
                // ======================================
                // 3. Load Existing Non-Deleted Slider
                // ======================================

                var slider = await _unitOfWork

                    .Repository<Slider>()

                    .GetQueryable()

                    .AsNoTracking()

                    .FirstOrDefaultAsync(s =>
                        s.Id == id &&
                        !s.IsDeleted
                    );


                if (slider == null)
                {
                    return NotFound(

                        "اسلایدر موردنظر یافت نشد " +
                        "یا در زباله‌دان قرار دارد."

                    );
                }


                // ======================================
                // 4. Map Existing Slider To ViewModel
                // ======================================

                var model = new SliderFormViewModel
                {
                    Id = slider.Id,

                    LinkUrl = slider.LinkUrl,

                    SortOrder = slider.SortOrder,

                    IsActive = slider.IsActive,

                    CurrentImageUrl = slider.ImageUrl
                };


                // ======================================
                // 5. Return Dynamic Partial View
                // ======================================

                return PartialView(
                    "_AddOrEdit",
                    model
                );
            }
            catch (Exception ex)
            {
                // ======================================
                // 6. Record Internal Error
                // ======================================

                System.Diagnostics.Trace.TraceError(

                    "Slider form loading failed. SliderId: {0}. Error: {1}",

                    id,

                    ex

                );


                return StatusCode(

                    500,

                    "خطایی هنگام بارگذاری اطلاعات اسلایدر رخ داد."

                );
            }
        }

        // ==========================================
        // D.14.9-A.2.3.3.1
        // Secure Slider Create And Update
        // Safe Image Replacement
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Sliders.AddOrEdit)]
        public async Task<IActionResult> AddOrEdit(SliderFormViewModel model)
        {
            // ======================================
            // 1. Initialize File Operation State
            // ======================================

#nullable enable annotations
            string? oldImageUrl = null;
#nullable restore annotations

#nullable enable annotations
            string? uploadedImageUrl = null;
#nullable restore annotations

            bool saveStarted = false;

            bool databaseSaved = false;


            try
            {
                var repository =
                    _unitOfWork.Repository<Slider>();

#nullable enable annotations
                Slider? sliderToUpdate = null;
#nullable restore annotations


                // ======================================
                // 2. Load Existing Slider Before Upload
                // ======================================

                if (model.Id > 0)
                {
                    sliderToUpdate = await repository
                        .GetQueryable()
                        .FirstOrDefaultAsync(s =>
                            s.Id == model.Id &&
                            !s.IsDeleted
                        );

                    if (sliderToUpdate == null)
                    {
                        return Json(new
                        {
                            success = false,
                            message =
                                "اسلایدر موردنظر یافت نشد یا به زباله‌دان منتقل شده است."
                        });
                    }

                    // Read the trusted image path
                    // directly from the database.

                    oldImageUrl = sliderToUpdate.ImageUrl;
                }


                // ======================================
                // 3. Protect Current Image Path
                // ======================================

                // IMPORTANT:
                //
                // Never trust CurrentImageUrl received
                // from the submitted form.
                //
                // Restore its value from the database.

                model.CurrentImageUrl = oldImageUrl;

                ModelState.Remove(
                    nameof(model.CurrentImageUrl)
                );


                // ======================================
                // 4. Validate Model
                // ======================================

                if (!ModelState.IsValid)
                {
                    return PartialView(
                        "_AddOrEdit",
                        model
                    );
                }


                // ======================================
                // 5. Validate Required Image
                // ======================================

                if (model.ImageFile == null &&
                    string.IsNullOrWhiteSpace(oldImageUrl))
                {
                    ModelState.AddModelError(

                        nameof(model.ImageFile),

                        "لطفاً تصویر معتبر اسلایدر را انتخاب کنید."

                    );

                    return PartialView(
                        "_AddOrEdit",
                        model
                    );
                }


                // ======================================
                // 6. Upload New Image
                // ======================================

                if (model.ImageFile != null)
                {
                    try
                    {
                        uploadedImageUrl = await _fileService
                            .UploadFileAsync(

                                model.ImageFile,

                                "sliders"

                            );
                    }
                    catch (ArgumentException)
                    {
                        ModelState.AddModelError(

                            nameof(model.ImageFile),

                            "فایل تصویر انتخاب‌شده نامعتبر است."

                        );

                        return PartialView(
                            "_AddOrEdit",
                            model
                        );
                    }
                    catch (InvalidOperationException)
                    {
                        ModelState.AddModelError(

                            nameof(model.ImageFile),

                            "بارگذاری تصویر انجام نشد. فرمت و حجم فایل را بررسی کنید."

                        );

                        return PartialView(
                            "_AddOrEdit",
                            model
                        );
                    }

                    if (string.IsNullOrWhiteSpace(uploadedImageUrl))
                    {
                        ModelState.AddModelError(

                            nameof(model.ImageFile),

                            "مسیر تصویر بارگذاری‌شده معتبر نیست."

                        );

                        return PartialView(
                            "_AddOrEdit",
                            model
                        );
                    }
                }


                // ======================================
                // 7. Determine Final Image Path
                // ======================================

#nullable enable annotations
                string? finalImageUrl =
#nullable restore annotations
                    uploadedImageUrl ?? oldImageUrl;

                if (string.IsNullOrWhiteSpace(finalImageUrl))
                {
                    ModelState.AddModelError(

                        nameof(model.ImageFile),

                        "تصویر اسلایدر مشخص نشده است."

                    );

                    return PartialView(
                        "_AddOrEdit",
                        model
                    );
                }


                // ======================================
                // 8. Normalize Destination URL
                // ======================================

#nullable enable annotations
                string? normalizedLinkUrl =
#nullable restore annotations
                    string.IsNullOrWhiteSpace(model.LinkUrl)

                        ? null

                        : model.LinkUrl.Trim();


                // ======================================
                // 9. Create Or Update Slider
                // ======================================

                bool isNewRecord = model.Id == 0;


                if (isNewRecord)
                {
                    // ----------------------------------
                    // Create New Slider
                    // ----------------------------------

                    var newSlider = new Slider
                    {
                        LinkUrl = normalizedLinkUrl,

                        SortOrder = model.SortOrder,

                        IsActive = model.IsActive,

                        IsDeleted = false,

                        ImageUrl = finalImageUrl
                    };

                    await repository.AddAsync(newSlider);
                }
                else
                {
                    // ----------------------------------
                    // Update Existing Slider
                    // ----------------------------------

                    if (sliderToUpdate == null)
                    {
                        throw new InvalidOperationException(
                            "Slider entity was not loaded."
                        );
                    }

                    sliderToUpdate.LinkUrl =
                        normalizedLinkUrl;

                    sliderToUpdate.SortOrder =
                        model.SortOrder;

                    sliderToUpdate.IsActive =
                        model.IsActive;

                    sliderToUpdate.ImageUrl =
                        finalImageUrl;

                    repository.Update(sliderToUpdate);
                }


                // ======================================
                // 10. Save Database Changes
                // ======================================

                saveStarted = true;

                await _unitOfWork.SaveChangesAsync();

                databaseSaved = true;


                // ======================================
                // 11. Safe Old Image Cleanup
                // ======================================

                // Delete the previous image only after
                // successful database persistence.

                if (!isNewRecord &&
                    !string.IsNullOrWhiteSpace(uploadedImageUrl) &&
                    !string.IsNullOrWhiteSpace(oldImageUrl) &&
                    !string.Equals(
                        oldImageUrl,
                        uploadedImageUrl,
                        StringComparison.OrdinalIgnoreCase
                    ) &&
                    oldImageUrl.StartsWith(
                        "/uploads/sliders/",
                        StringComparison.OrdinalIgnoreCase
                    ))
                {
                    try
                    {
                        // Check all slider records,
                        // including logically deleted records.

                        bool oldImageStillReferenced =
                            await repository
                                .GetQueryable()
                                .IgnoreQueryFilters()
                                .AsNoTracking()
                                .AnyAsync(s =>
                                    s.ImageUrl == oldImageUrl
                                );

                        if (!oldImageStillReferenced)
                        {
                            _fileService.DeleteFile(oldImageUrl);
                        }
                    }
                    catch (Exception cleanupException)
                    {
                        // Database changes have already
                        // been saved successfully.
                        //
                        // Cleanup failure must not change
                        // the operation result to failure.

                        System.Diagnostics.Trace.TraceError(

                            "Slider old image cleanup failed: {0}",

                            cleanupException

                        );
                    }
                }


                // ======================================
                // 12. Return Success
                // ======================================

                return Json(new
                {
                    success = true,

                    message = isNewRecord

                        ? "اسلایدر جدید با موفقیت ثبت شد."

                        : "اسلایدر با موفقیت ویرایش شد."
                });
            }
            catch (Exception ex)
            {
                // ======================================
                // 13. Safe New Image Cleanup
                // ======================================

                // Cleanup is permitted only when
                // database saving has not started.
                //
                // If SaveChangesAsync throws after
                // starting, the commit outcome may
                // be uncertain.
                //
                // Preserve the uploaded image in
                // that situation.

                if (!saveStarted &&
                    !databaseSaved &&
                    !string.IsNullOrWhiteSpace(uploadedImageUrl))
                {
                    try
                    {
                        _fileService.DeleteFile(
                            uploadedImageUrl
                        );
                    }
                    catch (Exception cleanupException)
                    {
                        System.Diagnostics.Trace.TraceError(

                            "Slider new image cleanup failed: {0}",

                            cleanupException

                        );
                    }
                }


                // ======================================
                // 14. Record Internal Error
                // ======================================

                System.Diagnostics.Trace.TraceError(

                    "Slider AddOrEdit failed: {0}",

                    ex

                );


                // ======================================
                // 15. Return Safe Error Response
                // ======================================

                if (saveStarted && !databaseSaved)
                {
                    return Json(new
                    {
                        success = false,

                        message =
                            "نتیجه ذخیره اطلاعات اسلایدر تأیید نشد. " +
                            "تصاویر موجود حفظ شده‌اند. " +
                            "لطفاً قبل از تلاش مجدد، وضعیت اسلایدر را بررسی کنید."
                    });
                }

                return Json(new
                {
                    success = false,

                    message =
                        "خطایی هنگام ثبت اطلاعات اسلایدر رخ داد. " +
                        "لطفاً مجدداً تلاش کنید."
                });
            }
        }

        // ==========================================
        // D.14.9-A.2.3.8.6
        // Secure Slider Data Loading
        // Authoritative Trash Count
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Sliders.View)]
        public async Task<IActionResult> LoadData()
        {
            // ======================================
            // 1. Initialize Slider Repository
            // ======================================

            var repository =
                _unitOfWork.Repository<Slider>();


            // ======================================
            // 2. Load Non-Deleted Slider Records
            // ======================================

            var data = await repository

                .GetQueryable()

                .AsNoTracking()

                .Where(s => !s.IsDeleted)

                .OrderBy(s => s.SortOrder)

                .ThenBy(s => s.Id)

                .Select(s => new
                {
                    s.Id,

                    s.ImageUrl,

                    s.LinkUrl,

                    s.SortOrder,

                    s.IsActive
                })

                .ToListAsync();


            // ======================================
            // 3. Calculate Actual Trash Count
            // ======================================

            int trashCount = await repository

                .GetQueryable()

                .IgnoreQueryFilters()

                .CountAsync(s => s.IsDeleted);


            // ======================================
            // 4. Return Standard JSON Response
            // ======================================

            return Json(new
            {
                data,

                trashCount
            });
        }

        // ==========================================
        // D.14.9-A.2.3.4.1
        // Secure Slider Publication Status
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Sliders.AddOrEdit)]
        [Authorize(Policy = Permissions.Sliders.ToggleStatus)]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            // ======================================
            // 1. Validate Slider Identifier
            // ======================================

            if (id <= 0)
            {
                return Json(new
                {
                    success = false,
                    message = "شناسه اسلایدر معتبر نیست."
                });
            }

            try
            {
                // ======================================
                // 2. Load Existing Slider
                // ======================================

                var repository =
                    _unitOfWork.Repository<Slider>();

                var slider = await repository
                    .GetQueryable()
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(s =>
                        s.Id == id
                    );

                if (slider == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "اسلایدر موردنظر یافت نشد."
                    });
                }


                // ======================================
                // 3. Protect Deleted Sliders
                // ======================================

                if (slider.IsDeleted)
                {
                    return Json(new
                    {
                        success = false,

                        message =
                            "این اسلایدر در زباله‌دان قرار دارد. " +
                            "ابتدا آن را بازیابی کنید."
                    });
                }


                // ======================================
                // 4. Determine New Publication Status
                // ======================================

                bool newStatus = !slider.IsActive;


                // ======================================
                // 5. Validate Before Activation
                // ======================================

                if (newStatus)
                {
                    // ----------------------------------
                    // 5.1. Validate Slider Image
                    // ----------------------------------

                    if (string.IsNullOrWhiteSpace(
                        slider.ImageUrl))
                    {
                        return Json(new
                        {
                            success = false,

                            message =
                                "امکان فعال‌سازی اسلایدر وجود ندارد؛ " +
                                "تصویر معتبری برای آن ثبت نشده است."
                        });
                    }


                    // ----------------------------------
                    // 5.2. Validate Display Order
                    // ----------------------------------

                    if (slider.SortOrder <= 0)
                    {
                        return Json(new
                        {
                            success = false,

                            message =
                                "امکان فعال‌سازی اسلایدر وجود ندارد؛ " +
                                "ترتیب نمایش آن معتبر نیست."
                        });
                    }


                    // ----------------------------------
                    // 5.3. Validate Destination URL
                    // ----------------------------------

                    if (!string.IsNullOrWhiteSpace(
                        slider.LinkUrl))
                    {
                        bool isValidUrl = Uri.TryCreate(

                            slider.LinkUrl.Trim(),

                            UriKind.Absolute,

                            out var destinationUri

                        );

                        if (!isValidUrl ||
                            destinationUri == null ||
                            (
                                destinationUri.Scheme !=
                                    Uri.UriSchemeHttp &&

                                destinationUri.Scheme !=
                                    Uri.UriSchemeHttps
                            ))
                        {
                            return Json(new
                            {
                                success = false,

                                message =
                                    "امکان فعال‌سازی اسلایدر وجود ندارد؛ " +
                                    "لینک مقصد آن معتبر نیست."
                            });
                        }
                    }
                }


                // ======================================
                // 6. Update Publication Status
                // ======================================

                slider.IsActive = newStatus;

                repository.Update(slider);


                // ======================================
                // 7. Save Database Changes
                // ======================================

                await _unitOfWork.SaveChangesAsync();


                // ======================================
                // 8. Return Standard JSON Response
                // ======================================

                return Json(new
                {
                    success = true,

                    isActive = slider.IsActive,

                    message = slider.IsActive

                        ? "اسلایدر با موفقیت فعال شد."

                        : "اسلایدر با موفقیت غیرفعال شد."
                });
            }
            catch (Exception ex)
            {
                // ======================================
                // 9. Record Internal Error
                // ======================================

                System.Diagnostics.Trace.TraceError(

                    "Slider ToggleStatus failed. SliderId: {0}. Error: {1}",

                    id,

                    ex

                );

                return Json(new
                {
                    success = false,

                    message =
                        "خطایی هنگام تغییر وضعیت اسلایدر رخ داد. " +
                        "لطفاً وضعیت فعلی اسلایدر را بررسی کنید."
                });
            }
        }

        // ==========================================
        // D.14.9-A.2.3.4.2
        // Secure Slider Soft Delete
        // Preserve Physical Image
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Sliders.Delete)]
        public async Task<IActionResult> Delete(int id)
        {
            // ======================================
            // 1. Validate Slider Identifier
            // ======================================

            if (id <= 0)
            {
                return Json(new
                {
                    success = false,
                    message = "شناسه اسلایدر معتبر نیست."
                });
            }

            try
            {
                // ======================================
                // 2. Load Existing Slider
                // ======================================

                var repository =
                    _unitOfWork.Repository<Slider>();

                var slider = await repository
                    .GetQueryable()
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(s =>
                        s.Id == id
                    );

                if (slider == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "اسلایدر موردنظر یافت نشد."
                    });
                }


                // ======================================
                // 3. Prevent Duplicate Soft Delete
                // ======================================

                if (slider.IsDeleted)
                {
                    return Json(new
                    {
                        success = false,

                        message =
                            "این اسلایدر قبلاً به زباله‌دان منتقل شده است."
                    });
                }


                // ======================================
                // 4. Apply Soft Delete Policy
                // ======================================

                // IMPORTANT:
                //
                // Never delete the physical image here.
                //
                // Preserve ImageUrl for future restoration.
                //
                // Do not call FileService.DeleteFile.
                //
                // Do not perform HardDelete.

                slider.IsDeleted = true;

                slider.IsActive = false;


                // ======================================
                // 5. Update Slider Entity
                // ======================================

                repository.Update(slider);


                // ======================================
                // 6. Save Database Changes
                // ======================================

                await _unitOfWork.SaveChangesAsync();


                // ======================================
                // 7. Return Success
                // ======================================

                return Json(new
                {
                    success = true,

                    message =
                        "اسلایدر با موفقیت به زباله‌دان منتقل شد."
                });
            }
            catch (Exception ex)
            {
                // ======================================
                // 8. Record Internal Error
                // ======================================

                System.Diagnostics.Trace.TraceError(

                    "Slider Soft Delete failed. SliderId: {0}. Error: {1}",

                    id,

                    ex

                );

                return Json(new
                {
                    success = false,

                    message =
                        "خطایی هنگام انتقال اسلایدر به زباله‌دان رخ داد. " +
                        "لطفاً وضعیت فعلی اسلایدر را بررسی کنید."
                });
            }
        }

        #region Trash / Recycle Bin

        // ==========================================
        // D.14.9-A.2.3.6.6.2
        // Secure Slider Trash Data Loading
        // ==========================================

        [HttpGet]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        [Authorize(Policy = Permissions.Sliders.View)]
        public async Task<IActionResult> LoadTrashModal()
        {
            var data = await _unitOfWork
                .Repository<Slider>()
                .GetQueryable()
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(s => s.IsDeleted)
                .OrderBy(s => s.SortOrder)
                .ThenBy(s => s.Id)
                .ToListAsync();

            return PartialView(
                "_TrashSliderList",
                data
            );
        }

        // ==========================================
        // D.14.9-A.2.3.5.1
        // Secure Slider Restoration
        // Restore Without Automatic Publication
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Sliders.Restore)]
        public async Task<IActionResult> Restore(int id)
        {
            // ======================================
            // 1. Validate Slider Identifier
            // ======================================

            if (id <= 0)
            {
                return Json(new
                {
                    success = false,
                    message = "شناسه اسلایدر معتبر نیست."
                });
            }

            try
            {
                // ======================================
                // 2. Load Slider Including Deleted Records
                // ======================================

                var repository =
                    _unitOfWork.Repository<Slider>();

                var slider = await repository
                    .GetQueryable()
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(s =>
                        s.Id == id
                    );

                if (slider == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "اسلایدر موردنظر یافت نشد."
                    });
                }


                // ======================================
                // 3. Validate Soft Delete Status
                // ======================================

                if (!slider.IsDeleted)
                {
                    return Json(new
                    {
                        success = false,

                        message =
                            "این اسلایدر در زباله‌دان قرار ندارد " +
                            "و نیازی به بازیابی آن نیست."
                    });
                }


                // ======================================
                // 4. Apply Restoration Policy
                // ======================================

                // IMPORTANT:
                //
                // Restoring a slider must not publish
                // it automatically.
                //
                // Preserve the physical image and
                // all existing slider information.

                slider.IsDeleted = false;

                slider.IsActive = false;


                // ======================================
                // 5. Update Slider Entity
                // ======================================

                repository.Update(slider);


                // ======================================
                // 6. Save Database Changes
                // ======================================

                await _unitOfWork.SaveChangesAsync();


                // ======================================
                // 7. Return Standard JSON Response
                // ======================================

                return Json(new
                {
                    success = true,

                    isActive = slider.IsActive,

                    message =
                        "اسلایدر با موفقیت بازیابی شد " +
                        "و در وضعیت غیرفعال قرار گرفت."
                });
            }
            catch (Exception ex)
            {
                // ======================================
                // 8. Record Internal Error
                // ======================================

                System.Diagnostics.Trace.TraceError(

                    "Slider Restore failed. SliderId: {0}. Error: {1}",

                    id,

                    ex

                );

                return Json(new
                {
                    success = false,

                    message =
                        "خطایی هنگام بازیابی اسلایدر رخ داد. " +
                        "لطفاً وضعیت فعلی اسلایدر را بررسی کنید."
                });
            }
        }

        // ==========================================
        // D.14.9-A.2.3.5.2
        // Protected Slider Hard Delete Endpoint
        // Permanent Deletion Disabled
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Permissions.Sliders.Delete)]
        public IActionResult HardDelete(int id)
        {
            // ======================================
            // 1. Validate Slider Identifier
            // ======================================

            if (id <= 0)
            {
                return Json(new
                {
                    success = false,
                    message = "شناسه اسلایدر معتبر نیست."
                });
            }


            // ======================================
            // 2. Enforce Global Soft Delete Policy
            // ======================================

            // IMPORTANT:
            //
            // Permanent deletion is disabled.
            //
            // Do not call Repository.Delete().
            //
            // Do not call Repository.HardDelete().
            //
            // Do not call FileService.DeleteFile().
            //
            // Do not modify the database.
            //
            // Preserve all existing slider records
            // and their physical images.


            // ======================================
            // 3. Return Protected JSON Response
            // ======================================

            return Json(new
            {
                success = false,

                message =
                    "حذف دائمی اسلایدرها در حال حاضر غیرفعال است. " +
                    "اطلاعات اسلایدر و تصویر آن در زباله‌دان حفظ می‌شود."
            });
        }

        #endregion
    }
}
