using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Domain.Interfaces
{
    public interface IFileService
    {
        // آپلود فایل و دریافت مسیر ذخیره شده
        Task<string> UploadFileAsync(IFormFile file, string folderName);

        // حذف فایل در صورت پاک شدن رکورد یا ویرایش عکس
        void DeleteFile(string filePath);
    }
}
