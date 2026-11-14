using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gbook.Web.Areas.Administrator.Controllers
{
    [Area("Administrator")]
    [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme)]
    public abstract class AdminBaseController : Controller
    {
        // در اینجا می‌توانید لاگیک‌های مشترک بین تمام کنترلرهای پنل مدیریت را قرار دهید
    }
}
