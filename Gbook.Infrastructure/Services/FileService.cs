using Gbook.Domain.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Infrastructure.Services
{
    public class FileService : IFileService
    {
        private readonly IWebHostEnvironment _webHostEnvironment;

        // لیست پسوندهای مجاز برای امنیت بیشتر
        private readonly string[] _allowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

        public FileService(IWebHostEnvironment webHostEnvironment)
        {
            _webHostEnvironment = webHostEnvironment;
        }

        public async Task<string> UploadFileAsync(IFormFile file, string folderName)
        {
            if (file == null || file.Length == 0)
                throw new ArgumentException("فایل بارگذاری شده نامعتبر است.");

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            // متغیرهای پیش‌فرض برای تصاویر
            long maxFileSize = 2 * 1024 * 1024; // 2 مگابایت
            string[] allowedExts = _allowedExtensions; // { ".jpg", ".jpeg", ".png", ".webp" }

            // تغییر محدودیت‌ها اگر آپلود مربوط به محصول دیجیتال باشد
            if (folderName == "digital_products")
            {
                maxFileSize = 100 * 1024 * 1024; // 100 مگابایت برای فایل‌های دیجیتال (میتوانید تغییر دهید)
                                                 // پسوندهای مجاز برای فایل‌های دانلودی را اینجا اضافه کنید
                allowedExts = new[] { ".zip", ".rar", ".pdf", ".mp3", ".mp4", ".docx", ".epub" };
            }

            // بررسی پسوند فایل
            if (!allowedExts.Contains(extension))
                throw new InvalidOperationException($"فرمت فایل مجاز نیست. فرمت‌های مجاز برای این بخش: {string.Join(", ", allowedExts)}");

            // بررسی حجم فایل
            if (file.Length > maxFileSize)
                throw new InvalidOperationException($"حجم فایل نباید بیشتر از {maxFileSize / (1024 * 1024)} مگابایت باشد.");

            // مسیر اصلی پوشه wwwroot
            string webRootPath = _webHostEnvironment.WebRootPath;

            // ساخت مسیر کامل پوشه مقصد
            string uploadPath = Path.Combine(webRootPath, "uploads", folderName);

            // اگر پوشه وجود نداشت، آن را می‌سازیم
            if (!Directory.Exists(uploadPath))
            {
                Directory.CreateDirectory(uploadPath);
            }

            // تولید نام یکتا برای فایل
            string uniqueFileName = $"{Guid.NewGuid()}{extension}";
            string fullPath = Path.Combine(uploadPath, uniqueFileName);

            // ذخیره فیزیکی فایل روی سرور
            using (var fileStream = new FileStream(fullPath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            // بازگرداندن مسیر نسبی برای ذخیره در دیتابیس
            return $"/uploads/{folderName}/{uniqueFileName}";
        }


        public void DeleteFile(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) return;

            string webRootPath = _webHostEnvironment.WebRootPath;

            // حذف کاراکتر '/' از ابتدای مسیر تا Path.Combine درست کار کند
            if (filePath.StartsWith("/"))
            {
                filePath = filePath.Substring(1);
            }

            string fullPath = Path.Combine(webRootPath, filePath);

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
    }
}
