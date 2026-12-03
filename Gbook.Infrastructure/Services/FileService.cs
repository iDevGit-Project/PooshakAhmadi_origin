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

        private static readonly string[] ImageExtensions =
        {
            ".jpg",
            ".jpeg",
            ".png",
            ".webp"
        };

        private static readonly string[] DigitalExtensions =
        {
            ".zip",
            ".rar",
            ".pdf",
            ".mp3",
            ".mp4",
            ".docx",
            ".epub"
        };

        private const long MaxImageSize =
            2L * 1024 * 1024;

        private const long MaxDigitalFileSize =
            100L * 1024 * 1024;

        public FileService(
            IWebHostEnvironment webHostEnvironment)
        {
            _webHostEnvironment = webHostEnvironment;
        }

        // ==========================================
        // D.14.9-A
        // Secure File Upload
        // ==========================================

        public async Task<string> UploadFileAsync(
            IFormFile file,
            string folderName)
        {
            // ======================================
            // 1. Validate File
            // ======================================

            if (file == null || file.Length <= 0)
            {
                throw new ArgumentException(
                    "فایل بارگذاری‌شده معتبر نیست."
                );
            }

            // ======================================
            // 2. Validate Folder Name
            // ======================================

            if (string.IsNullOrWhiteSpace(folderName) ||
                folderName.Length > 50 ||
                !folderName.All(c =>
                    (c >= 'a' && c <= 'z') ||
                    (c >= 'A' && c <= 'Z') ||
                    (c >= '0' && c <= '9') ||
                    c == '_' ||
                    c == '-'))
            {
                throw new InvalidOperationException(
                    "نام پوشه مقصد معتبر نیست."
                );
            }

            // ======================================
            // 3. Detect File Type
            // ======================================

            string extension = Path
                .GetExtension(file.FileName)
                .ToLowerInvariant();

            bool isDigital =
                string.Equals(
                    folderName,
                    "digital_products",
                    StringComparison.OrdinalIgnoreCase
                );

            string[] allowedExtensions =
                isDigital
                    ? DigitalExtensions
                    : ImageExtensions;

            long maxFileSize =
                isDigital
                    ? MaxDigitalFileSize
                    : MaxImageSize;

            // ======================================
            // 4. Validate Extension
            // ======================================

            if (!allowedExtensions.Contains(extension))
            {
                throw new InvalidOperationException(
                    "فرمت فایل انتخاب‌شده مجاز نیست."
                );
            }

            // ======================================
            // 5. Validate File Size
            // ======================================

            if (file.Length > maxFileSize)
            {
                long maxSizeMb =
                    maxFileSize / (1024 * 1024);

                throw new InvalidOperationException(
                    $"حجم فایل نباید بیشتر از {maxSizeMb} مگابایت باشد."
                );
            }

            // ======================================
            // 6. Validate Image Signature
            // ======================================

            if (!isDigital)
            {
                bool isValidImage =
                    await ValidateImageSignatureAsync(
                        file,
                        extension
                    );

                if (!isValidImage)
                {
                    throw new InvalidOperationException(
                        "محتوای فایل با فرمت تصویر انتخاب‌شده مطابقت ندارد."
                    );
                }
            }

            // ======================================
            // 7. Prepare Upload Directory
            // ======================================

            string webRootPath =
                _webHostEnvironment.WebRootPath;

            if (string.IsNullOrWhiteSpace(webRootPath))
            {
                throw new InvalidOperationException(
                    "مسیر ذخیره‌سازی فایل‌ها در سرور مشخص نیست."
                );
            }

            string uploadRoot = Path.Combine(
                webRootPath,
                "uploads"
            );

            string uploadPath = Path.Combine(
                uploadRoot,
                folderName
            );

            Directory.CreateDirectory(uploadPath);

            // ======================================
            // 8. Generate Secure File Name
            // ======================================

            string uniqueFileName =
                $"{Guid.NewGuid():N}{extension}";

            string fullPath = Path.Combine(
                uploadPath,
                uniqueFileName
            );

            // ======================================
            // 9. Save File Safely
            // ======================================

            try
            {
                using (var fileStream = new FileStream(
                    fullPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None))
                {
                    await file.CopyToAsync(fileStream);
                }

                return
                    $"/uploads/{folderName}/{uniqueFileName}";
            }
            catch
            {
                // Remove partially uploaded file.

                try
                {
                    if (File.Exists(fullPath))
                    {
                        File.Delete(fullPath);
                    }
                }
                catch
                {
                    // Preserve original upload exception.
                }

                throw;
            }
        }

        // ==========================================
        // Validate Image File Signature
        // ==========================================

        private static async Task<bool>
            ValidateImageSignatureAsync(
                IFormFile file,
                string extension)
        {
            byte[] header = new byte[12];

            using var stream = file.OpenReadStream();

            int totalRead = 0;

            while (totalRead < header.Length)
            {
                int read = await stream.ReadAsync(
                    header,
                    totalRead,
                    header.Length - totalRead
                );

                if (read == 0)
                    break;

                totalRead += read;
            }

            // JPEG
            if (extension == ".jpg" ||
                extension == ".jpeg")
            {
                return totalRead >= 3 &&
                       header[0] == 0xFF &&
                       header[1] == 0xD8 &&
                       header[2] == 0xFF;
            }

            // PNG
            if (extension == ".png")
            {
                byte[] pngSignature =
                {
                    0x89, 0x50, 0x4E, 0x47,
                    0x0D, 0x0A, 0x1A, 0x0A
                };

                return totalRead >= 8 &&
                       header.Take(8)
                           .SequenceEqual(pngSignature);
            }

            // WEBP
            if (extension == ".webp")
            {
                return totalRead >= 12 &&
                       header[0] == 0x52 &&
                       header[1] == 0x49 &&
                       header[2] == 0x46 &&
                       header[3] == 0x46 &&
                       header[8] == 0x57 &&
                       header[9] == 0x45 &&
                       header[10] == 0x42 &&
                       header[11] == 0x50;
            }

            return false;
        }

        // ==========================================
        // D.14.9-A
        // Secure File Deletion
        // ==========================================

        public void DeleteFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                return;

            string webRootPath =
                _webHostEnvironment.WebRootPath;

            if (string.IsNullOrWhiteSpace(webRootPath))
            {
                throw new InvalidOperationException(
                    "مسیر اصلی فایل‌های سرور مشخص نیست."
                );
            }

            // Normalize separators.
            string normalizedPath = filePath
                .Trim()
                .Replace('\\', '/')
                .TrimStart('/');

            // Only files under uploads can be deleted.
            if (!normalizedPath.StartsWith(
                "uploads/",
                StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException(
                    "حذف فایل خارج از پوشه آپلود مجاز نیست."
                );
            }

            string uploadsRoot = Path.GetFullPath(
                Path.Combine(
                    webRootPath,
                    "uploads"
                )
            );

            string fullPath = Path.GetFullPath(
                Path.Combine(
                    webRootPath,
                    normalizedPath.Replace(
                        '/',
                        Path.DirectorySeparatorChar
                    )
                )
            );

            string uploadsRootWithSeparator =
                Path.TrimEndingDirectorySeparator(
                    uploadsRoot
                ) + Path.DirectorySeparatorChar;

            // Prevent directory traversal.
            if (!fullPath.StartsWith(
                uploadsRootWithSeparator,
                OperatingSystem.IsWindows()
                    ? StringComparison.OrdinalIgnoreCase
                    : StringComparison.Ordinal))
            {
                throw new UnauthorizedAccessException(
                    "مسیر فایل برای حذف معتبر نیست."
                );
            }

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
    }
    //public class FileService : IFileService
    //{
    //    private readonly IWebHostEnvironment _webHostEnvironment;

    //    // لیست پسوندهای مجاز برای امنیت بیشتر
    //    private readonly string[] _allowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

    //    public FileService(IWebHostEnvironment webHostEnvironment)
    //    {
    //        _webHostEnvironment = webHostEnvironment;
    //    }

    //    public async Task<string> UploadFileAsync(IFormFile file, string folderName)
    //    {
    //        if (file == null || file.Length == 0)
    //            throw new ArgumentException("فایل بارگذاری شده نامعتبر است.");

    //        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

    //        // متغیرهای پیش‌فرض برای تصاویر
    //        long maxFileSize = 2 * 1024 * 1024; // 2 مگابایت
    //        string[] allowedExts = _allowedExtensions; // { ".jpg", ".jpeg", ".png", ".webp" }

    //        // تغییر محدودیت‌ها اگر آپلود مربوط به محصول دیجیتال باشد
    //        if (folderName == "digital_products")
    //        {
    //            maxFileSize = 100 * 1024 * 1024; // 100 مگابایت برای فایل‌های دیجیتال (میتوانید تغییر دهید)
    //                                             // پسوندهای مجاز برای فایل‌های دانلودی را اینجا اضافه کنید
    //            allowedExts = new[] { ".zip", ".rar", ".pdf", ".mp3", ".mp4", ".docx", ".epub" };
    //        }

    //        // بررسی پسوند فایل
    //        if (!allowedExts.Contains(extension))
    //            throw new InvalidOperationException($"فرمت فایل مجاز نیست. فرمت‌های مجاز برای این بخش: {string.Join(", ", allowedExts)}");

    //        // بررسی حجم فایل
    //        if (file.Length > maxFileSize)
    //            throw new InvalidOperationException($"حجم فایل نباید بیشتر از {maxFileSize / (1024 * 1024)} مگابایت باشد.");

    //        // مسیر اصلی پوشه wwwroot
    //        string webRootPath = _webHostEnvironment.WebRootPath;

    //        // ساخت مسیر کامل پوشه مقصد
    //        string uploadPath = Path.Combine(webRootPath, "uploads", folderName);

    //        // اگر پوشه وجود نداشت، آن را می‌سازیم
    //        if (!Directory.Exists(uploadPath))
    //        {
    //            Directory.CreateDirectory(uploadPath);
    //        }

    //        // تولید نام یکتا برای فایل
    //        string uniqueFileName = $"{Guid.NewGuid()}{extension}";
    //        string fullPath = Path.Combine(uploadPath, uniqueFileName);

    //        // ذخیره فیزیکی فایل روی سرور
    //        using (var fileStream = new FileStream(fullPath, FileMode.Create))
    //        {
    //            await file.CopyToAsync(fileStream);
    //        }

    //        // بازگرداندن مسیر نسبی برای ذخیره در دیتابیس
    //        return $"/uploads/{folderName}/{uniqueFileName}";
    //    }


    //    public void DeleteFile(string filePath)
    //    {
    //        if (string.IsNullOrEmpty(filePath)) return;

    //        string webRootPath = _webHostEnvironment.WebRootPath;

    //        // حذف کاراکتر '/' از ابتدای مسیر تا Path.Combine درست کار کند
    //        if (filePath.StartsWith("/"))
    //        {
    //            filePath = filePath.Substring(1);
    //        }

    //        string fullPath = Path.Combine(webRootPath, filePath);

    //        if (File.Exists(fullPath))
    //        {
    //            File.Delete(fullPath);
    //        }
    //    }
    //}
}
