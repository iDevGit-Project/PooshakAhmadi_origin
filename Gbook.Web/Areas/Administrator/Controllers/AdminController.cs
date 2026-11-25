using Gbook.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gbook.Web.Areas.Administrator.Controllers
{
    [Area("Administrator")]
    [Authorize(
        Roles =
            SystemRoles.Developer + "," +
            SystemRoles.SuperAdmin + "," +
            SystemRoles.Admin)]
    public class AdminController : AdminBaseController
    {
        // ==========================================
        // Administrator Dashboard
        // ==========================================

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        // ==========================================
        // Developer Diagnostics
        // Development Environment Only
        // ==========================================

        [HttpGet]
        [Authorize(Roles = SystemRoles.Developer)]
        public IActionResult TestMyClaims(
            [FromServices] IWebHostEnvironment environment)
        {
            if (!environment.IsDevelopment())
                return NotFound();

            var claims = User.Claims
                .Select(c => new
                {
                    c.Type,
                    c.Value
                })
                .ToList();

            return Json(claims);
        }
    }
}
