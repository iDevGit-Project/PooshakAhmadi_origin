using Gbook.Domain.Interfaces;
using Gbook.Infrastructure.DbTools;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gbook.Web.Areas.Administrator.Controllers
{
    [Area("Administrator")] 
    [Route("Administrator/[controller]")]
    [Authorize]
    public class DatabaseManagementController : AdminBaseController
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IWebHostEnvironment _env;

        public DatabaseManagementController(IUnitOfWork unitOfWork, IWebHostEnvironment env)
        {
            _unitOfWork = unitOfWork;
            _env = env;
        }

        [HttpGet("Backup")]
        [Authorize(Policy = Permissions.DeveloperDatabaseManagement.Index)]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost("GenerateBackup")]
        [Authorize(Policy = Permissions.DeveloperDatabaseManagement.GenerateBackup)]
        [ValidateAntiForgeryToken] // امنیت: جلوگیری از حملات CSRF
        public async Task<IActionResult> GenerateBackup(CancellationToken cancellationToken)
        {
            try
            {
                // ۱. تعیین یک پوشه امن خارج از wwwroot (تا فایل‌ها مستقیماً از طریق URL قابل دانلود نباشند)
                var backupFolder = Path.Combine(_env.ContentRootPath, "App_Data", "DBBackups");

                if (!Directory.Exists(backupFolder))
                {
                    Directory.CreateDirectory(backupFolder);
                }

                // ۲. تولید نام فایل منحصر‌به‌فرد بر اساس تاریخ و زمان
                var fileName = $"Backup_{DateTime.Now:yyyyMMdd_HHmmss}.bak";
                var backupPath = Path.Combine(backupFolder, fileName);

                // ۳. فراخوانی متد بکاپ از UnitOfWork
                await _unitOfWork.BackupDatabaseAsync(backupPath, cancellationToken);

                // ۴. خواندن فایل تولید شده و ارسال آن به عنوان خروجی برای دانلود
                var memory = new MemoryStream();
                using (var stream = new FileStream(backupPath, FileMode.Open))
                {
                    await stream.CopyToAsync(memory, cancellationToken);
                }
                memory.Position = 0;

                // (اختیاری) حذف فایل از سرور پس از ارسال به کاربر برای جلوگیری از اشغال فضای سرور
                System.IO.File.Delete(backupPath);

                return File(memory, "application/octet-stream", fileName);
            }
            catch (Exception ex)
            {
                // ثبت لاگ ارور در اینجا (مثلا با Serilog)
                return BadRequest(new { message = "خطایی در فرآیند تهیه نسخه پشتیبان رخ داد.", details = ex.Message });
            }
        }
    }
}
