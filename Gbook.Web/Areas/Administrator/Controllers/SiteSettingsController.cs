using Gbook.Domain.Entities;
using Gbook.Domain.Interfaces;
using Gbook.Web.Areas.Administrator.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gbook.Web.Areas.Administrator.Controllers
{
    [Area("Administrator")]
    [Authorize]
    public class SiteSettingsController : Controller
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateSettings(SiteSettingViewModel model)
        {
            try
            {
                var repository = _unitOfWork.Repository<SiteSetting>();
                var settingsList = await repository.GetAllAsync();
                var settingEntity = settingsList.FirstOrDefault();

                bool isNewRecord = false;

                if (settingEntity == null)
                {
                    settingEntity = new SiteSetting();
                    isNewRecord = true;
                }

                // بروزرسانی فیلدهای متنی
                settingEntity.SupportPhoneNumber = model.SupportPhoneNumber;
                settingEntity.DeveloperName = model.DeveloperName;
                settingEntity.StoreVersion = model.StoreVersion;

                // مدیریت آپلود لوگو
                if (model.StoreLogo != null && model.StoreLogo.Length > 0)
                {
                    if (!string.IsNullOrEmpty(settingEntity.StoreLogoPath))
                        _fileService.DeleteFile(settingEntity.StoreLogoPath);

                    settingEntity.StoreLogoPath = await _fileService.UploadFileAsync(model.StoreLogo, SettingsFolder);
                }

                // مدیریت آپلود نماد الکترونیک
                if (model.EnamadImage != null && model.EnamadImage.Length > 0)
                {
                    if (!string.IsNullOrEmpty(settingEntity.EnamadImagePath))
                        _fileService.DeleteFile(settingEntity.EnamadImagePath);

                    settingEntity.EnamadImagePath = await _fileService.UploadFileAsync(model.EnamadImage, SettingsFolder);
                }

                // مدیریت آپلود ساماندهی
                if (model.SamandehiImage != null && model.SamandehiImage.Length > 0)
                {
                    if (!string.IsNullOrEmpty(settingEntity.SamandehiImagePath))
                        _fileService.DeleteFile(settingEntity.SamandehiImagePath);

                    settingEntity.SamandehiImagePath = await _fileService.UploadFileAsync(model.SamandehiImage, SettingsFolder);
                }

                // مدیریت آپلود جشنواره
                if (model.FestivalImage != null && model.FestivalImage.Length > 0)
                {
                    if (!string.IsNullOrEmpty(settingEntity.FestivalImagePath))
                        _fileService.DeleteFile(settingEntity.FestivalImagePath);

                    settingEntity.FestivalImagePath = await _fileService.UploadFileAsync(model.FestivalImage, SettingsFolder);
                }

                // ذخیره در دیتابیس
                if (isNewRecord)
                {
                    await repository.AddAsync(settingEntity);
                }
                else
                {
                    repository.Update(settingEntity);
                }

                await _unitOfWork.SaveChangesAsync();

                return Json(new { success = true, message = "تنظیمات سایت با موفقیت بروزرسانی شد." });
            }
            catch (Exception ex)
            {
                // لاگ کردن خطای ex در اینجا پیشنهاد می‌شود
                return Json(new { success = false, message = "خطایی در پردازش اطلاعات رخ داد: " + ex.Message });
            }
        }
    }
}
