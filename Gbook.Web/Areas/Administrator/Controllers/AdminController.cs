using PooshakAhmadi.Domain.Enums;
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
            [FromServices] ApplicationDbContext db,
            [FromServices] Microsoft.AspNetCore.Mvc.Infrastructure.IActionDescriptorCollectionProvider actions,
            CancellationToken cancellationToken)
        {
            if (!int.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var actor))
                return Forbid();
            var rules = PanelPermissions.Navigation(actions);
            var allowed = await PanelPermissionFilter.AllowedAsync(db, User, actor, rules, cancellationToken);
            ViewData["PanelNavigation"] = allowed;
            ViewData["CanListOrders"] = allowed.Contains(PanelPermissions.OrderListKey);
            ViewData["CanDelegateAdmin"] = PanelPermissions.ShowDelegation(User, allowed);
            ViewData["ShowGuide"] = allowed.Contains("Dashboard.Guide");
            var showOrders = allowed.Contains("Dashboard.OrderSummary");
            ViewData["ShowOrders"] = showOrders;
            var counts = showOrders ? await ReadCountsAsync(db, cancellationToken) : new Dictionary<OrderStatus, int>();

            ViewData["Bulletin"] = allowed.Contains("Dashboard.Notices")
                ? DashboardBulletin.Read(UpdateDirectory, User) : new DashboardBulletin(Array.Empty<DashboardUpdate>(), false);
            return View(counts);
        }

        private static Task<Dictionary<OrderStatus, int>> ReadCountsAsync(
            ApplicationDbContext db, CancellationToken cancellationToken) =>
            db.Orders.AsNoTracking().GroupBy(order => order.Status)
                .Select(group => new { Status = group.Key, Count = group.Count() })
                .ToDictionaryAsync(row => row.Status, row => row.Count, cancellationToken);

        [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> OrderSummary(
            [FromServices] ApplicationDbContext db, CancellationToken cancellationToken)
        {
            if (!int.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var actor))
                return Forbid();

            var summaryRules = PanelPermissions.Navigation(HttpContext.RequestServices
                .GetRequiredService<Microsoft.AspNetCore.Mvc.Infrastructure.IActionDescriptorCollectionProvider>())
                .Where(r => r.Key is "Dashboard.OrderSummary" or "Admin.Index").ToArray();
            Response.ContentType = "text/event-stream";
            Response.Headers["X-Accel-Buffering"] = "no";
            HttpContext.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpResponseBodyFeature>()?.DisableBuffering();

            // Bound the stream lifetime so reconnects also renew the authentication check.
#nullable enable annotations
            string? previous = null;
#nullable restore annotations
            try
            {
                using var timer = new PeriodicTimer(TimeSpan.FromSeconds(3));
                for (var tick = 0; tick < 20; tick++)
                {
                    var allowed = await PanelPermissionFilter.AllowedAsync(
                        db, User, actor, summaryRules, cancellationToken);
                    if (!allowed.Contains("Dashboard.OrderSummary") || !allowed.Contains("Admin.Index"))
                    {
                        await Response.WriteAsync("event: revoked\ndata: {}\n\n", cancellationToken);
                        return new EmptyResult();
                    }

                    var counts = await ReadCountsAsync(db, cancellationToken);
                    var snapshot = JsonSerializer.Serialize(counts.OrderBy(pair => pair.Key)
                        .ToDictionary(pair => (int)pair.Key, pair => pair.Value));
                    if (snapshot != previous || tick % 5 == 0)
                    {
                        await Response.WriteAsync(snapshot != previous ? $"data: {snapshot}\n\n" : ": keep-alive\n\n", cancellationToken);
                        await Response.Body.FlushAsync(cancellationToken);
                        previous = snapshot;
                    }
                    if (!await timer.WaitForNextTickAsync(cancellationToken)) break;
                }
                await Response.WriteAsync("event: renew\ndata: {}\n\n", cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
            return new EmptyResult();
        }

        // ==========================================
        // Developer Diagnostics
        // Development Environment Only
        // ==========================================

        // Only explicitly published notices belong here. DeveloperNotes remain private.
        private string UpdateDirectory => DashboardBulletin.Folder(
            HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().ContentRootPath);

        [HttpPost, ValidateAntiForgeryToken, System.ComponentModel.DisplayName("انتشار اطلاعیه")]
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

        [HttpPost, ValidateAntiForgeryToken, System.ComponentModel.DisplayName("لغو انتشار اطلاعیه")]
        public IActionResult WithdrawUpdate(Guid id)
        {
            if (!ModelState.IsValid || id == Guid.Empty) return BadRequest();
            if (!User.IsInRole(SystemRoles.Developer) &&
                !DashboardBulletin.Read(UpdateDirectory, User).Items.Any(item => item.Id == id))
                return Forbid();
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
