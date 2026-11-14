using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gbook.Web.Areas.Administrator.Controllers
{
    [Area("Administrator")]
    [Authorize]
    public class AdminController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        // برای اینکه دقیقا ببینیم سیستم چه کلیم‌هایی را برای کاربر لاگین شده می‌شناسد، یک اکشن تستی ایجاد میکنیم
        [HttpGet]
        public IActionResult TestMyClaims()
        {
            var claims = User.Claims.Select(c => new { c.Type, c.Value }).ToList();
            return Json(claims);
        }
    }
}
