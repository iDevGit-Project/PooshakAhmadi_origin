using System.Text.Json;
using Gbook.Web.Areas.Administrator.Models;
using Gbook.Domain.Context;
using Microsoft.EntityFrameworkCore;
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
        public async Task<IActionResult> Index(
            [FromServices] ApplicationDbContext db, CancellationToken cancellationToken)
        {
            if (!int.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var actor))
                return Forbid();
            var allowed = await PanelPermissionFilter.AllowedAsync(db, User, actor, PanelPermissions.Dashboard, cancellationToken);
            ViewData["ShowGuide"] = allowed.Contains("Dashboard.Guide");
            var showOrders = allowed.Contains("Dashboard.OrderSummary");
            ViewData["ShowOrders"] = showOrders;
            var counts = !showOrders ? new Dictionary<PooshakAhmadi.Domain.Enums.OrderStatus, int>() :
                await db.Orders.AsNoTracking()
                .GroupBy(order => order.Status)
                .Select(group => new { Status = group.Key, Count = group.Count() })
                .ToDictionaryAsync(row => row.Status, row => row.Count, cancellationToken);

            ViewData["Bulletin"] = DashboardBulletin.Read(UpdateDirectory, User);
            return View(counts);
        }

        // ==========================================
        // Developer Diagnostics
        // Development Environment Only
        // ==========================================

        // Only explicitly published notices belong here. DeveloperNotes remain private.
        private string UpdateDirectory => DashboardBulletin.Folder(
            HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().ContentRootPath);

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = SystemRoles.Developer)]
        public IActionResult PublishUpdate(DashboardUpdateInput input)
        {
            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(input.Title) || input.Title.Trim().Length < 3
                || string.IsNullOrWhiteSpace(input.Message) || input.Message.Trim().Length < 5
                || input.Audience is not ("all" or "admin" or "super" or "developer"))
            {
                TempData["ErrorMessage"] = "عنوان، متن و مخاطب اطلاعیه را بررسی کنید.";
                return RedirectToAction(nameof(Index));
            }

            var item = new DashboardUpdate(Guid.NewGuid(), DateTimeOffset.UtcNow, input.Audience,
                input.Title.Trim(), input.Message.Trim());
            var target = Path.Combine(UpdateDirectory, $"{item.Id:N}.json");
            try
            {
                Directory.CreateDirectory(UpdateDirectory);
                System.IO.File.WriteAllText(target + ".tmp", JsonSerializer.Serialize(item));
                System.IO.File.Move(target + ".tmp", target);
                TempData["SuccessMessage"] = "اطلاعیه در پیشخوان مخاطبان منتشر شد.";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                TempData["ErrorMessage"] = "انتشار انجام نشد. دسترسی نوشتن پوشهٔ اطلاعیه‌ها را بررسی کنید.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = SystemRoles.Developer)]
        public IActionResult WithdrawUpdate(Guid id)
        {
            if (!ModelState.IsValid || id == Guid.Empty) return BadRequest();
            var path = Path.Combine(UpdateDirectory, $"{id:N}.json");
            try
            {
                System.IO.File.Move(path, path + ".archived");
                TempData["SuccessMessage"] = "اطلاعیه بایگانی شد و دیگر نمایش داده نمی‌شود.";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                TempData["ErrorMessage"] = "بایگانی انجام نشد. وضعیت اطلاعیه را بررسی کنید.";
            }
            return RedirectToAction(nameof(Index));
        }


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
