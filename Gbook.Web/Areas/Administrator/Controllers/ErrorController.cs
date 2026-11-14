using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Gbook.Web.Areas.Administrator.Controllers
{
    public class ErrorController : AdminBaseController
    {
        [Route("Error/HttpError")]
        public IActionResult HttpError(int statusCode)
        {
            if (statusCode == 404)
            {
                var statusCodeReExecuteFeature = HttpContext.Features.Get<IStatusCodeReExecuteFeature>();
                var originalPath = statusCodeReExecuteFeature?.OriginalPath;
                if (!string.IsNullOrEmpty(originalPath) && originalPath.StartsWith("/Administrator", StringComparison.OrdinalIgnoreCase))
                {
                    // این خط به موتور ویو می‌فهماند که در حال حاضر در ناحیه ادمین هستیم
                    RouteData.Values["Areas"] = "Administrator";
                    return View("~/Areas/Administrator/Views/Shared/NotFound.cshtml");
                }
                return View("~/Areas/Administrator/Views/Shared/NotFound.cshtml");
            }
            return View("Error");
        }
    }
}
