using Gbook.Domain.Common;
using Gbook.Domain.Entities;
using Gbook.Domain.Interfaces;
using Gbook.Web.Areas.Administrator.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gbook.Web.Areas.Administrator.Controllers
{
    [Area("Administrator")]
    [Authorize(Roles = SystemRoles.Developer + "," + SystemRoles.SuperAdmin + "," + SystemRoles.Admin)]
    public partial class SiteSettingsController : AdminBaseController
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IFileService _fileService;

        // پوشه ثابت برای ذخیره فایل‌های تنظیمات سایت
        private const string SettingsFolder = "site_settings";

        public SiteSettingsController(IUnitOfWork unitOfWork, IFileService fileService)
        {
            _unitOfWork = unitOfWork;
            _fileService = fileService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // استفاده از ریپازیتوری جنریک برای واکشی اولین رکورد تنظیمات
            var settingsList = await _unitOfWork.Repository<SiteSetting>().GetAllAsync();
            var currentSetting = settingsList.FirstOrDefault();

            var model = new SiteSettingViewModel();

            if (currentSetting != null)
            {
                model.SupportPhoneNumber = currentSetting.SupportPhoneNumber;
                model.DeveloperName = currentSetting.DeveloperName;
                model.StoreVersion = currentSetting.StoreVersion;
                model.CurrentStoreLogoPath = currentSetting.StoreLogoPath;
                model.CurrentEnamadImagePath = currentSetting.EnamadImagePath;
                model.CurrentSamandehiImagePath = currentSetting.SamandehiImagePath;
                model.CurrentFestivalImagePath = currentSetting.FestivalImagePath;
            }

            return View(model);
        }

        // ==========================================
        // D.14.9-A.2.1
        // Secure Site Settings Image Replacement
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateSettings(SiteSettingViewModel model)
        {
            // ======================================
            // 1. Track Uploaded And Previous Files
            // ======================================

            // فایل‌های جدیدی که طی این درخواست
            // با موفقیت روی سرور ذخیره شده‌اند.
            var newUploadedFiles = new List<string>();

            // مسیر تصاویر قبلی که فقط پس از
            // ذخیره موفق دیتابیس باید حذف شوند.
            var oldFilesToDelete = new List<string>();

            try
            {
                // ======================================
                // 2. Load Existing Settings
                // ======================================

                var repository =
                    _unitOfWork.Repository<SiteSetting>();

                var settingsList =
                    await repository.GetAllAsync();

                var settingEntity =
                    settingsList.FirstOrDefault();

                bool isNewRecord = false;

                if (settingEntity == null)
                {
                    settingEntity = new SiteSetting();

                    isNewRecord = true;
                }

                // ======================================
                // 3. Update Text Information
                // ======================================

                settingEntity.SupportPhoneNumber =
                    model.SupportPhoneNumber;

                settingEntity.DeveloperName =
                    model.DeveloperName;

                settingEntity.StoreVersion =
                    model.StoreVersion;


                // ======================================
                // 4. Upload Store Logo
                // ======================================

                if (model.StoreLogo != null &&
                    model.StoreLogo.Length > 0)
                {
                    string newLogoPath =
                        await _fileService.UploadFileAsync(
                            model.StoreLogo,
                            SettingsFolder
                        );

                    newUploadedFiles.Add(newLogoPath);

                    if (!string.IsNullOrWhiteSpace(
                            settingEntity.StoreLogoPath))
                    {
                        oldFilesToDelete.Add(
                            settingEntity.StoreLogoPath
                        );
                    }

                    settingEntity.StoreLogoPath =
                        newLogoPath;
                }


                // ======================================
                // 5. Upload Enamad Image
                // ======================================

                if (model.EnamadImage != null &&
                    model.EnamadImage.Length > 0)
                {
                    string newEnamadPath =
                        await _fileService.UploadFileAsync(
                            model.EnamadImage,
                            SettingsFolder
                        );

                    newUploadedFiles.Add(newEnamadPath);

                    if (!string.IsNullOrWhiteSpace(
                            settingEntity.EnamadImagePath))
                    {
                        oldFilesToDelete.Add(
                            settingEntity.EnamadImagePath
                        );
                    }

                    settingEntity.EnamadImagePath =
                        newEnamadPath;
                }


                // ======================================
                // 6. Upload Samandehi Image
                // ======================================

                if (model.SamandehiImage != null &&
                    model.SamandehiImage.Length > 0)
                {
                    string newSamandehiPath =
                        await _fileService.UploadFileAsync(
                            model.SamandehiImage,
                            SettingsFolder
                        );

                    newUploadedFiles.Add(
                        newSamandehiPath
                    );

                    if (!string.IsNullOrWhiteSpace(
                            settingEntity.SamandehiImagePath))
                    {
                        oldFilesToDelete.Add(
                            settingEntity.SamandehiImagePath
                        );
                    }

                    settingEntity.SamandehiImagePath =
                        newSamandehiPath;
                }


                // ======================================
                // 7. Upload Festival Image
                // ======================================

                if (model.FestivalImage != null &&
                    model.FestivalImage.Length > 0)
                {
                    string newFestivalPath =
                        await _fileService.UploadFileAsync(
                            model.FestivalImage,
                            SettingsFolder
                        );

                    newUploadedFiles.Add(
                        newFestivalPath
                    );

                    if (!string.IsNullOrWhiteSpace(
                            settingEntity.FestivalImagePath))
                    {
                        oldFilesToDelete.Add(
                            settingEntity.FestivalImagePath
                        );
                    }

                    settingEntity.FestivalImagePath =
                        newFestivalPath;
                }


                // ======================================
                // 8. Save Settings To Database
                // ======================================

                if (isNewRecord)
                {
                    await repository.AddAsync(
                        settingEntity
                    );
                }
                else
                {
                    repository.Update(
                        settingEntity
                    );
                }

                await _unitOfWork.SaveChangesAsync();
            }
            catch (Exception)
            {
                // ======================================
                // 9. Rollback Newly Uploaded Files
                // ======================================

                // اگر آپلود یکی از تصاویر یا ذخیره
                // دیتابیس شکست بخورد، فایل‌های جدید
                // این درخواست پاک‌سازی می‌شوند.
                //
                // تصاویر قبلی دست‌نخورده باقی می‌مانند.

                foreach (string newFilePath in newUploadedFiles)
                {
                    try
                    {
                        _fileService.DeleteFile(
                            newFilePath
                        );
                    }
                    catch
                    {
                        // خطای پاک‌سازی نباید خطای
                        // اصلی عملیات را پنهان کند.
                    }
                }

                return Json(new
                {
                    success = false,

                    message =
                        "بروزرسانی تنظیمات سایت انجام نشد. " +
                        "تصاویر قبلی حفظ شده‌اند. " +
                        "لطفاً اطلاعات و فایل‌های انتخاب‌شده را بررسی کنید."
                });
            }


            // ======================================
            // 10. Delete Previous Images
            // ======================================

            // این بخش فقط پس از موفقیت
            // SaveChangesAsync اجرا می‌شود.

            foreach (string oldFilePath in
                     oldFilesToDelete.Distinct())
            {
                try
                {
                    _fileService.DeleteFile(
                        oldFilePath
                    );
                }
                catch
                {
                    // دیتابیس با موفقیت ذخیره شده است.
                    //
                    // شکست حذف تصویر قدیمی نباید
                    // باعث ناموفق اعلام شدن ذخیره شود.
                    //
                    // فایل قدیمی ممکن است باقی بماند
                    // و بعداً نیازمند پاک‌سازی باشد.
                }
            }


            // ======================================
            // 11. Return Success
            // ======================================

            return Json(new
            {
                success = true,

                message =
                    "تنظیمات سایت با موفقیت بروزرسانی شد."
            });
        }
    }
}
