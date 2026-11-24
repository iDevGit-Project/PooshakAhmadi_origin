using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Gbook.Web.Areas.Administrator.Controllers
{
    [Area("Administrator")]
    [Authorize(AuthenticationSchemes = "Identity.Application")]
    public abstract class AdminBaseController : Controller
    {
        // در اینجا می‌توانید لاگیک‌های مشترک بین تمام کنترلرهای پنل مدیریت را قرار دهید
    }
}
