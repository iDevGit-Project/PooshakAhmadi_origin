#nullable enable annotations
using System.ComponentModel;
using System.Security.Claims;
using Gbook.Domain.Context;
using Gbook.Domain.Entities;
using Gbook.Infrastructure.DbTools;
using Gbook.Web.Areas.Administrator.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Gbook.Web.Areas.Administrator.Controllers;

// One rule per logical MVC operation. GET and POST of the same form share a switch.
// These restrictions supplement, never replace, the original role and policy checks.
internal sealed record PanelRule(string Key, string Group, string Title, bool Inherited,
    string[][] RoleSets, string[] Parents)
{
    // A custom role only supplements an existing panel membership. It cannot grant panel login.
    internal bool Eligible(string role) => RoleSets.All(set => set.Contains(role, StringComparer.OrdinalIgnoreCase)
        || (!ApplicationRole.IsSystem(role) && set.Contains("Admin")));

    internal bool DefaultFor(string role)
    {
        // Customer roles require an explicit grant even for actions with no role restriction.
        if (!Inherited ||
            string.Equals(role, Gbook.Domain.Common.SystemRoles.Buyer, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(role, Gbook.Domain.Common.SystemRoles.User, StringComparison.OrdinalIgnoreCase))
            return false;
        // Never widen an existing grant when the list of eligible roles grows.
        if (Key.StartsWith("SiteSettings.") || Key.StartsWith("UserManagement."))
            return role is "Developer" or "SuperAdmin";
        return RoleSets.All(set => set.Contains(role, StringComparer.OrdinalIgnoreCase));
    }

    internal string MarkerFor(string role) => DefaultFor(role) ? "!" + Key : Key;
    internal bool Enabled(string role, IEnumerable<string> markers) => DefaultFor(role) != markers.Contains(MarkerFor(role));
}

internal static class PanelPermissions
{
    private static readonly Dictionary<string, string> Groups = new()
    {
        ["Account"] = "حساب کاربری", ["PanelProfile"] = "حساب کاربری",
        ["Admin"] = "پیشخوان مدیریت", ["Warehouse"] = "مدیریت انبارها",
        ["WarehouseInventory"] = "موجودی و گردش انبار", ["ProductVariantManagement"] = "تنوع محصول و SKU",
        ["UserManagement"] = "مدیریت کاربران", ["SiteSettings"] = "تنظیمات سایت",
        ["Role"] = "مدیریت نقش‌ها و دسترسی‌ها", ["Brand"] = "مدیریت برندها",
        ["Category"] = "مدیریت دسته‌بندی‌ها", ["Slider"] = "مدیریت اسلایدرها",
        ["Product"] = "مدیریت محصولات", ["DeveloperNote"] = "یادداشت‌های توسعه‌دهنده"
    };

    // Only the operations that were already available before granular controls inherit access.
    private static readonly Dictionary<string, string> Existing = new()
    {
        ["Brand.LoadBrands"] = "بارگذاری جدول برندها",
        ["Category.LoadCategories"] = "بارگذاری جدول دسته‌بندی‌ها",
        ["Slider.LoadData"] = "بارگذاری جدول اسلایدرها",
        ["DeveloperNote.LoadData"] = "بارگذاری فهرست یادداشت‌ها",
        ["DeveloperNote.Details"] = "مشاهدهٔ جزئیات یادداشت",
        ["DeveloperNote.Delete"] = "حذف یادداشت",
        ["Warehouse.Index"] = "مشاهدهٔ انبارها", ["Warehouse.Create"] = "ایجاد انبار",
        ["Warehouse.SetDefault"] = "تعیین انبار پیش‌فرض",
        ["WarehouseInventory.Index"] = "مشاهدهٔ موجودی",
        ["WarehouseInventory.Initialize"] = "ایجاد رکورد موجودی",
        ["WarehouseInventory.OpeningStock"] = "ثبت موجودی اول دوره",
        ["WarehouseInventory.StockIn"] = "ورود کالا", ["WarehouseInventory.StockOut"] = "خروج کالا",
        ["WarehouseInventory.AdjustStock"] = "اصلاح موجودی",
        ["WarehouseInventory.TransactionHistory"] = "تاریخچهٔ گردش موجودی",
        ["WarehouseInventory.UpdateStockAlerts"] = "تنظیم هشدارهای موجودی",
        ["ProductVariantManagement.Index"] = "مشاهدهٔ تنوع‌ها",
        ["ProductVariantManagement.Create"] = "ایجاد تنوع",
        ["ProductVariantManagement.UpdatePrice"] = "ویرایش قیمت تنوع",
        ["ProductVariantManagement.SetDefaultVariant"] = "انتخاب تنوع پیش‌فرض",
        ["ProductVariantManagement.ToggleVariantStatus"] = "تغییر وضعیت تنوع",
        ["ProductVariantManagement.DeleteVariant"] = "حذف تنوع",
        ["ProductVariantManagement.RestoreVariant"] = "بازیابی تنوع",
        ["SiteSettings.Index"] = "مشاهدهٔ تنظیمات", ["SiteSettings.UpdateSettings"] = "ذخیرهٔ تنظیمات",
        ["SiteSettings.Shipping"] = "مشاهدهٔ تنظیمات روش‌ها و تعرفه‌های ارسال",
        ["SiteSettings.SaveShippingMethod"] = "ذخیرهٔ روش ارسال",
        ["SiteSettings.SaveShippingRate"] = "ذخیرهٔ تعرفهٔ ارسال",
        ["UserManagement.Index"] = "مشاهدهٔ کاربران", ["UserManagement.Details"] = "جزئیات کاربر",
        ["UserManagement.ResetSuperAdminPassword"] = "بازنشانی گذرواژهٔ مدیر ارشد",
        ["SaleSettings.Customers"] = "مشاهدهٔ صلاحیت خرید عمده",
        ["SaleSettings.SetWholesaleApproval"] = "تأیید یا لغو صلاحیت خرید عمده",
        ["Admin.Index"] = "مشاهدهٔ پیشخوان", ["Account.ChangePassword"] = "تغییر گذرواژهٔ شخصی",
        ["Admin.TestMyClaims"] = "بررسی مشخصات دسترسی در محیط توسعه",
        ["Role.SetRoleStatus"] = "تعلیق و فعال‌سازی نقش سفارشی",
        ["Category.Trash"] = "مشاهدهٔ سطل زباله", ["Category.Restore"] = "بازیابی دسته‌بندی",
        ["Category.GetDeletedCategories"] = "دریافت دسته‌بندی‌های حذف‌شده",
        ["Category.GetCategoriesForTransfer"] = "دریافت مقصدهای انتقال",
        ["Brand.GetDeletedBrands"] = "مشاهدهٔ برندهای حذف‌شده", ["Brand.GetDeletedCount"] = "تعداد برندهای حذف‌شده",
        ["Slider.LoadTrashModal"] = "مشاهدهٔ سطل زباله", ["Slider.HardDelete"] = "حذف دائمی اسلایدر",
        ["Product.LoadTrashTable"] = "بارگذاری جدول سطل زباله"
    };

    // Keep authentication, access-denied and logout available independently of dashboard access.
    private static readonly HashSet<string> BuiltIn = new()
    {
        "Account.Login", "Account.LoginWith2fa", "Account.Logout", "PanelProfile.Index",
        "Account.ForgotPassword", "Account.AccessDenied", "Error.HttpError", "Admin.OrderSummary",
        "AdminPermissions.ManagePermissions", "Role.Index", "Role.Edit", "Role.Create", "Role.Delete", "Role.ManagePermissions"
    };

    private static readonly Dictionary<string, Permissions.PermissionDto> Policies =
        Permissions.GenerateAllPermissions(true).ToDictionary(p => p.PolicyName);
    private static readonly HashSet<string> Ordinary =
        Permissions.GenerateAllPermissions(false).Select(p => p.PolicyName).ToHashSet();

    // These original MVC operations already have their own policy switch.
    // A future action reusing one of those policies still gets a separate, opt-in switch.
    private static readonly HashSet<string> OriginalPolicyActions = new()
    {
        "Brand.Index", "Brand.AddOrEdit", "Brand.ToggleStatus", "Brand.Delete", "Brand.Restore",
        "Category.Index", "Category.Create", "Category.Edit", "Category.Delete", "Category.ToggleStatus", "Category.GetDeletedCount",
        "Product.Index", "Product.LoadTable", "Product.Create", "Product.Edit", "Product.Delete", "Product.ToggleStatus",
        "SaleSettings.Product", "SaleSettings.SaveProduct", "SaleSettings.SavePack", "SaleSettings.DisablePack",
        "SaleSettings.SaveFestival", "SaleSettings.DisableFestival",
        "Product.Trash", "Product.GetDeletedCount", "Product.GetDeletedProducts", "Product.Restore", "Product.HardDelete", "Product.ProductReview",
        "ProductGallery.Index", "ProductGallery.AddImage", "ProductGallery.DeleteImage", "ProductGallery.DeleteSelectedImages", "ProductGallery.SetMainImage",
        "ProductPropertyValue.ProductProperty", "ProductPropertyValue.AddProperty", "ProductPropertyValue.EditProperty",
        "ProductPropertyValue.DeleteProperty", "ProductPropertyValue.ChangeStatusProperty",
        "Slider.Index", "Slider.AddOrEdit", "Slider.ToggleStatus", "Slider.Delete", "Slider.Restore",
        "DeveloperNote.Index", "DeveloperNote.AddOrEdit", "DatabaseManagement.Index", "DatabaseManagement.GenerateBackup"
    };

    internal static PanelRule? Describe(ControllerActionDescriptor action)
    {
        if (!action.RouteValues.TryGetValue("area", out var area) ||
            !string.Equals(area, "Administrator", StringComparison.OrdinalIgnoreCase) ||
            action.EndpointMetadata.OfType<IAllowAnonymous>().Any()) return null;

        var key = action.ControllerName + "." + action.ActionName;
        if (BuiltIn.Contains(key)) return null;
        var auth = action.EndpointMetadata.OfType<IAuthorizeData>().ToArray();
        var parents = auth.Select(a => a.Policy).OfType<string>().Where(Policies.ContainsKey).Distinct().ToArray();
        var inherited = Existing.TryGetValue(key, out var title);
        if (parents.Length > 0 && OriginalPolicyActions.Contains(key)) return null;

        var sets = auth.Where(a => !string.IsNullOrWhiteSpace(a.Roles))
            .Select(a => a.Roles!.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).ToList();
        if (parents.Any(p => !Ordinary.Contains(p))) sets.Add(new[] { "Developer" });
        var group = action.ControllerTypeInfo.GetCustomAttributes(true).OfType<DisplayNameAttribute>().FirstOrDefault()?.DisplayName
            ?? Groups.GetValueOrDefault(action.ControllerName)
            ?? parents.Select(p => Policies[p].GroupName).FirstOrDefault()
            ?? action.ControllerName;
        title ??= action.MethodInfo.GetCustomAttributes(true).OfType<DisplayNameAttribute>().FirstOrDefault()?.DisplayName
            ?? action.ActionName;
        if (parents.Length > 0)
            title += " (نیازمند " + string.Join(" و ", parents.Select(p => Policies[p].DisplayName.Trim())) + ")";
        return new PanelRule(key, group, title, inherited, sets.ToArray(), parents);
    }

    // Dashboard sections share one MVC action. Only staff can see them.
    internal static readonly PanelRule Delegation = new("AdminPermissions.ManagePermissions",
        "مدیریت نقش‌ها و دسترسی‌ها", "مدیریت دسترسی‌های مدیر فروشگاه در محدودهٔ مجوزهای مدیر ارشد",
        true, new[] { new[] { "SuperAdmin" } }, Array.Empty<string>());

    internal static readonly PanelRule[] Dashboard =
    {
        Delegation,
        new("Dashboard.Notices", "پیشخوان مدیریت", "دریافت اطلاعیه‌ها مطابق مخاطبان انتشار", true,
            new[] { new[] { "Admin", "SuperAdmin", "Developer" } }, Array.Empty<string>()),
        new("Dashboard.OrderSummary", "پیشخوان مدیریت", "مشاهدهٔ وضعیت سفارش‌ها", true,
            new[] { new[] { "Admin", "SuperAdmin", "Developer" } }, Array.Empty<string>()),
        new("Dashboard.Guide", "پیشخوان مدیریت", "راهنمای پنل", true,
            new[] { new[] { "Admin", "SuperAdmin", "Developer" } }, Array.Empty<string>())
    };

    internal static bool ShowDelegation(ClaimsPrincipal user, HashSet<string> allowed) =>
        user.IsInRole("SuperAdmin") && !user.IsInRole("Admin") && !user.IsInRole("Developer") &&
        allowed.Contains(Delegation.Key);

    internal const string OrderListKey = "Order.Index";

    internal static PanelRule[] Navigation(IActionDescriptorCollectionProvider provider) =>
        Rules(provider).Where(r => r.Key is OrderListKey or "Order.Details" or "Order.Returns" or "Order.RegisterReturn"
            or "Order.ChangeReturn" or "Admin.Index" or "Account.ChangePassword"
            or "SiteSettings.Index" or "SiteSettings.UpdateSettings" or "SiteSettings.Shipping"
            or "SiteSettings.SaveShippingMethod" or "SiteSettings.SaveShippingRate"
            or "Admin.PublishUpdate" or "Admin.WithdrawUpdate"
            or "AdminPermissions.ManagePermissions" or "UserManagement.ResetSuperAdminPassword"
            or "Warehouse.Index" or "Warehouse.Create" or "WarehouseInventory.Index" ||
            r.Key.StartsWith("Payments.") || r.Key.StartsWith("SaleSettings.") ||
            r.Key.StartsWith("Dashboard.") || r.Key.StartsWith("PanelProfile.")).ToArray();

    internal static List<PanelRule> Rules(IActionDescriptorCollectionProvider provider) =>
        provider.ActionDescriptors.Items.OfType<ControllerActionDescriptor>()
            .Select(Describe).OfType<PanelRule>().Concat(Dashboard).GroupBy(r => r.Key)
            .Select(g => g.First() with { RoleSets = g.SelectMany(r => r.RoleSets).ToArray() })
            .OrderBy(r => r.Key, StringComparer.Ordinal).ToList();

    internal static List<RoleClaimViewModel> Form(string role, IEnumerable<Claim> claims, List<PanelRule> rules)
    {
        bool developer = role.Equals("Developer", StringComparison.OrdinalIgnoreCase);
        var grants = claims.Where(c => c.Type == "Permission").Select(c => c.Value).ToHashSet();
        var markers = claims.Where(c => c.Type == ApplicationRole.PanelRuleClaim).Select(c => c.Value).ToHashSet();
        var rows = Policies.Values.Select(p => new RoleClaimViewModel
        {
            Type = "Permission", Value = p.PolicyName, GroupName = p.GroupName switch
            {
                "DeveloperNotes" => "یادداشت‌های توسعه‌دهنده",
                "DeveloperDatabaseManagement" => "پشتیبان‌گیری پایگاه داده",
                _ => p.GroupName
            },
            DisplayName = p.PolicyName switch
            {
                Permissions.Products.LoadTable => "بارگذاری جدول محصولات (نیازمند مشاهدهٔ محصولات)",
                Permissions.Sliders.ToggleStatus => "تغییر وضعیت (نیازمند افزودن یا ویرایش اسلایدر)",
                _ => p.DisplayName.Trim()
            }, Locked = developer || !Ordinary.Contains(p.PolicyName),
            Selected = developer || Ordinary.Contains(p.PolicyName) && grants.Contains(p.PolicyName)
        }).ToList();
        foreach (var r in rules)
            rows.Add(new RoleClaimViewModel
            {
                Type = ApplicationRole.PanelRuleClaim, Value = r.Key, GroupName = r.Group,
                DisplayName = r.Title, Locked = developer || !r.Eligible(role),
                Selected = developer || (r.Eligible(role) && r.Enabled(role, markers))
            });
        void Fixed(string group, string title, bool allowed) => rows.Add(new RoleClaimViewModel
            { Type = "Fixed", GroupName = group, DisplayName = title, Value = title, Locked = true, Selected = allowed });
        // Role structure, diagnostics and privileged account recovery are never delegated.
        Fixed("گزارش‌های مدیریتی", "گزارش‌های سیستم و ورود", developer);
        Fixed("گزارش‌های مدیریتی", "گزارش عملیات", developer);
        // Continuous indexes for editable fields only. Locked values never round-trip.
        return rows.OrderBy(x => x.Locked).ToList();
    }
}

public sealed class PanelPermissionFilter(ApplicationDbContext db, IActionDescriptorCollectionProvider actions)
    : IAsyncAuthorizationFilter, IAsyncResultFilter
{
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        if (context.Result is ViewResult view &&
            context.ActionDescriptor.RouteValues.TryGetValue("area", out var area) && area == "Administrator" &&
            view.ViewData["CanListOrders"] is not bool &&
            context.HttpContext.User is { Identity.IsAuthenticated: true } user &&
            int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
        {
            var rules = PanelPermissions.Navigation(actions);
            var controller = context.ActionDescriptor.RouteValues["controller"];
            var parent = controller switch
            {
                "WarehouseInventory" => "Warehouse",
                "Warehouse" when context.ActionDescriptor.RouteValues["action"] != "Index" => controller,
                _ => null
            };
            // The navigation rules already include Warehouse.Index.
            var allowed = await AllowedAsync(db, user, id, rules, context.HttpContext.RequestAborted);
            view.ViewData["PanelNavigation"] = allowed;
            view.ViewData["CanListParent"] = parent != null && allowed.Contains(parent + ".Index");
            view.ViewData["CanListOrders"] = allowed.Contains(PanelPermissions.OrderListKey);
            view.ViewData["CanDelegateAdmin"] = PanelPermissions.ShowDelegation(user, allowed);
        }
        await next();
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (context.ActionDescriptor is not ControllerActionDescriptor action ||
            PanelPermissions.Describe(action) is not { } rule) return;
        var principal = context.HttpContext.User;
        if (principal.Identity?.IsAuthenticated != true ||
            !int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out int id))
        {
            context.Result = new ChallengeResult();
            return;
        }

        if (!(await AllowedAsync(db, principal, id, new[] { rule }, context.HttpContext.RequestAborted)).Contains(rule.Key))
            context.Result = new ForbidResult();
    }

    internal static async Task<HashSet<string>> AllowedAsync(ApplicationDbContext db, ClaimsPrincipal principal,
        int id, PanelRule[] rules, CancellationToken cancellationToken)
    {
        var allowed = new HashSet<string>();
        var personal = rules.All(r => r.Parents.Length == 0) ? new List<string>() :
            await db.UserClaims.Where(c => c.UserId == id && c.ClaimType == "Permission")
                .Select(c => c.ClaimValue!).ToListAsync(cancellationToken);
        var memberships = await (from membership in db.UserRoles
            join user in db.Users on membership.UserId equals user.Id
            join role in db.Roles on membership.RoleId equals role.Id
            where membership.UserId == id && user.IsActive
            select new { role.Name, Claims = db.RoleClaims.Where(c => c.RoleId == role.Id &&
                (c.ClaimType == ApplicationRole.Suspension || c.ClaimType == ApplicationRole.PanelRuleClaim ||
                 c.ClaimType == "Permission")).Select(c => new { c.ClaimType, c.ClaimValue }).ToList() })
            .ToListAsync(cancellationToken);
        foreach (var membership in memberships)
        {
            var name = membership.Name;
            if (name == null || !principal.IsInRole(name)) continue;
            if (!ApplicationRole.IsSystem(name) && membership.Claims.Any(c =>
                c.ClaimType == ApplicationRole.Suspension && c.ClaimValue == "1")) continue;
            var markers = membership.Claims.Where(c => c.ClaimType == ApplicationRole.PanelRuleClaim)
                .Select(c => c.ClaimValue!).ToHashSet();
            foreach (var rule in rules)
            {
                if (name == "Developer")
                {
                    allowed.Add(rule.Key);
                    continue;
                }
                if (!rule.Eligible(name) || !rule.Enabled(name, markers)) continue;
                if (rule.Parents.All(p => personal.Contains(p) ||
                    membership.Claims.Any(c => c.ClaimType == "Permission" && c.ClaimValue == p)))
                    allowed.Add(rule.Key);
            }
        }
        return allowed;
    }
}
