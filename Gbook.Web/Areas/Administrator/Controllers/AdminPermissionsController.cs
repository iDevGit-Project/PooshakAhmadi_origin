using Gbook.Domain.Context;
using Gbook.Domain.Entities;
using Gbook.Web.Areas.Administrator.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Roles = Gbook.Web.Areas.Administrator.Constants.SystemRoles;

namespace Gbook.Web.Areas.Administrator.Controllers;

// The delegated route exposes only the permission form, never the role-management tabs.
[Authorize(Roles = Roles.SuperAdmin)]
public sealed class AdminPermissionsController(RoleManager<ApplicationRole> roles,
    UserManager<ApplicationUser> users, ApplicationDbContext db, ILogger<AdminPermissionsController> logger)
    : RolePermissionsBase(roles, users, db, logger)
{
    protected override bool Delegated => true;
}

public abstract class RolePermissionsBase(RoleManager<ApplicationRole> roles, UserManager<ApplicationUser> users,
    ApplicationDbContext db, ILogger logger) : AdminBaseController
{
    protected readonly RoleManager<ApplicationRole> _roleManager = roles;
    protected readonly UserManager<ApplicationUser> _userManager = users;
    protected readonly ApplicationDbContext _db = db;
    protected readonly ILogger _logger = logger;
    protected abstract bool Delegated { get; }

    private static string Revision(ApplicationRole role) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{role.Id}:{role.ConcurrencyStamp}")));

    private async Task<List<RoleClaimViewModel>> RowsAsync(ApplicationRole target, IList<Claim> claims, List<PanelRule> rules)
    {
        if (!int.TryParse(_userManager.GetUserId(User), out var actor)) return null;
        var required = Delegated ? Roles.SuperAdmin : Roles.Developer;
        if (!User.IsInRole(required)) return null;
        var memberships = await (from membership in _db.UserRoles.AsNoTracking()
            join account in _db.Users.AsNoTracking() on membership.UserId equals account.Id
            join role in _db.Roles.AsNoTracking() on membership.RoleId equals role.Id
            where membership.UserId == actor && account.IsActive
            select new { role.Id, role.Name }).ToListAsync(HttpContext.RequestAborted);
        var manager = memberships.SingleOrDefault(x => x.Name == required);
        if (manager == null) return null;
        var rows = PanelPermissions.Form(target.Name!, claims, rules);
        if (!Delegated) return rows;
        if (target.Name != Roles.Admin || memberships.Any(x => x.Id == target.Id || x.Name == Roles.Developer))
            return null;

        // Only the SuperAdmin role itself may supply grants, not another role or personal claims.
        var grants = await _db.RoleClaims.AsNoTracking().Where(x => x.RoleId == manager.Id)
            .Where(x => (x.ClaimType == "Permission" || x.ClaimType == ApplicationRole.PanelRuleClaim) && x.ClaimValue != null)
            .Select(x => new { x.ClaimType, x.ClaimValue }).ToListAsync(HttpContext.RequestAborted);
        var source = PanelPermissions.Form(required, grants.Select(x => new Claim(x.ClaimType!, x.ClaimValue!)), rules);
        var enabled = source.Where(x => x.Selected && !x.Locked).Select(x => (x.Type, x.Value)).ToHashSet();
        if (!enabled.Contains((ApplicationRole.PanelRuleClaim, PanelPermissions.Delegation.Key))) return null;
        var byKey = rules.ToDictionary(r => r.Key);
        foreach (var row in rows.Where(x => !x.Locked))
        {
            row.Locked = !enabled.Contains((row.Type, row.Value)) ||
                (row.Type == ApplicationRole.PanelRuleClaim &&
                 byKey[row.Value].Parents.Any(p => !enabled.Contains(("Permission", p))));
        }
        // Only editable entries get consecutive MVC collection indexes.
        return rows.OrderBy(x => x.Locked).ToList();
    }

    [HttpGet]
    public async Task<IActionResult> ManagePermissions(string id)
    {
        ApplicationRole role;
        if (Delegated)
        {
            role = await _roleManager.FindByNameAsync(Roles.Admin);
            if (role != null && id != null && id != role.Id.ToString()) return Forbid();
        }
        else
        {
            if (!int.TryParse(id, out var parsed) || parsed <= 0) return NotFound();
            role = await _roleManager.FindByIdAsync(id);
        }
        if (role == null) return NotFound();
        var rows = await RowsAsync(role, await _roleManager.GetClaimsAsync(role), PermissionRules());
        if (rows == null) return Forbid();
        ViewData["Delegated"] = Delegated;
        return View("~/Areas/Administrator/Views/Role/ManagePermissions.cshtml", new ManagePermissionsViewModel
        {
            RoleId = role.Id.ToString(), RoleName = role.Name!, RoleDisplayName = role.DisplayName,
            Revision = Revision(role), RoleClaims = rows
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ManagePermissions([FromForm] ManagePermissionsViewModel model)
    {
        if (model == null || !int.TryParse(model.RoleId, out var roleId) || roleId <= 0)
            return BadRequest();
        if (RouteData.Values["id"] is string pathId && pathId != model.RoleId) return Forbid();
        var submitted = model.RoleClaims;
        if (!Request.HasFormContentType) return BadRequest();

        var form = await Request.ReadFormAsync();
        var rules = PermissionRules();
        try
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var role = Delegated ? await _roleManager.FindByNameAsync(Roles.Admin)
                : await _roleManager.FindByIdAsync(model.RoleId);
            if (Delegated && role?.Id != roleId) return Forbid();
            if (role == null) return NotFound();
            if (string.Equals(role.Name, Roles.Developer, StringComparison.OrdinalIgnoreCase)) return Forbid();
            var claims = await _roleManager.GetClaimsAsync(role);
            var rows = await RowsAsync(role, claims, rules);
            if (rows == null) return Forbid();
            if (submitted == null || form["RoleId"].Count != 1 || role.Name != model.RoleName ||
                Revision(role) != model.Revision ||
                ModelState.Any(x => x.Key.StartsWith("RoleClaims", StringComparison.OrdinalIgnoreCase) && x.Value.Errors.Count != 0))
                return PermissionFormError();
            var expected = rows.Where(p => !p.Locked).ToDictionary(p => (p.Type, p.Value));
            if (submitted.Count != expected.Count) return PermissionFormError();
            var desired = new HashSet<(string Type, string Value)>();
            var managed = new HashSet<(string Type, string Value)>();
            var byKey = rules.ToDictionary(r => r.Key);
            for (int i = 0; i < submitted.Count; i++)
            {
                var item = submitted[i];
                if (item == null || !expected.Remove((item.Type, item.Value)) ||
                    !form.ContainsKey($"RoleClaims[{i}].Selected")) return PermissionFormError();
                var rule = item.Type == ApplicationRole.PanelRuleClaim ? byKey[item.Value] : null;
                var pair = (item.Type, rule?.MarkerFor(role.Name!) ?? item.Value);
                managed.Add(pair);
                if (item.Selected != (rule?.DefaultFor(role.Name!) ?? false)) desired.Add(pair);
            }
            // Do not touch suspension, unrelated claims, or restrictions outside this form.
            foreach (var group in claims.Where(c => managed.Contains((c.Type, c.Value)))
                .GroupBy(c => (c.Type, c.Value)))
            {
                if (group.Count() == 1 && desired.Remove(group.Key)) continue;
                var result = await _roleManager.RemoveClaimAsync(role, group.First());
                if (!result.Succeeded) throw new InvalidOperationException("Permission removal failed.");
            }
            foreach (var grant in desired)
            {
                var result = await _roleManager.AddClaimAsync(role, new Claim(grant.Type, grant.Value));
                if (!result.Succeeded) throw new InvalidOperationException("Permission assignment failed.");
            }
            await transaction.CommitAsync();
            AuditRole("PermissionsUpdated", role.Id);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Role permission update failed. RoleId: {RoleId}", roleId);
            TempData["ErrorMessage"] = "ذخیره دسترسی‌ها انجام نشد؛ تغییرات ناقص ثبت نمی‌شوند.";
            return RedirectToAction(nameof(ManagePermissions), new { id = model.RoleId });
        }
        TempData["SuccessMessage"] = "دسترسی‌های نقش با موفقیت به‌روزرسانی شد.";
        if (!Delegated) TempData["PermissionsUpdated"] = true;
        return BackToEditor();
    }

    private IActionResult BackToEditor() => RedirectToAction(Delegated ? nameof(ManagePermissions) : "Index", new { id = (string)null });

    private List<PanelRule> PermissionRules() => PanelPermissions.Rules(HttpContext.RequestServices
        .GetRequiredService<Microsoft.AspNetCore.Mvc.Infrastructure.IActionDescriptorCollectionProvider>());

    private IActionResult PermissionFormError()
    {
        TempData["ErrorMessage"] = "فرم دسترسی‌ها نامعتبر یا قدیمی است. صفحه را دوباره باز کنید. هیچ تغییری ثبت نشد.";
        return BackToEditor();
    }

    protected void AuditRole(string operation, int roleId)
    {
        HttpContext.Items[PanelHistoryFilter.RoleTarget] = "نقش " + roleId;
        try { _logger.LogInformation("Role operation {Operation}. ActorId: {ActorId}; RoleId: {RoleId}", operation, _userManager.GetUserId(User), roleId); }
        catch { /* Logging must not alter a committed result. */ }
    }
}
