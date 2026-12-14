using System.Security.Claims;
using Gbook.Web.Areas.Administrator.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Gbook.Web.Areas.Administrator.Controllers;

public sealed class PanelHistoryFilter : IAsyncActionFilter
{
    internal static readonly object LoginUser = new();
    internal static readonly object LoginSucceeded = new();
    internal static readonly object RoleTarget = new();

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var http = context.HttpContext;
        if (context.ActionDescriptor is not ControllerActionDescriptor action ||
            (!action.RouteValues.TryGetValue("area", out var area) || area != "Administrator") ||
            !(HttpMethods.IsPost(http.Request.Method) || HttpMethods.IsPut(http.Request.Method) ||
              HttpMethods.IsPatch(http.Request.Method) || HttpMethods.IsDelete(http.Request.Method)))
        {
            await next();
            return;
        }
        bool login = action.ControllerName == "Account" && action.ActionName == "Login";
        int.TryParse(http.User.FindFirstValue(ClaimTypes.NameIdentifier), out int actor);
        var authorized = http.User.IsInRole("Developer") || http.User.IsInRole("SuperAdmin") || http.User.IsInRole("Admin");
        var result = await next();
        try
        {
            if (login) actor = http.Items[LoginUser] is int id ? id : 0;
            else if (!authorized || actor <= 0) return;
            var status = login ? (http.Items[LoginSucceeded] is true ? "موفق" : "ناموفق") : Outcome(context, result);
            var ip = http.Connection.RemoteIpAddress;
            if (ip?.IsIPv4MappedToIPv6 == true) ip = ip.MapToIPv4();
            var target = http.Items[RoleTarget] is string role ? role : "";
            PanelHistory.Record(http.RequestServices, login, new PanelEvent(DateTimeOffset.UtcNow, actor,
                Label(action.ControllerName, action.ActionName), status, ip?.ToString() ?? "—",
                Device(http.Request.Headers.UserAgent.ToString()), target));
        }
        catch (Exception ex)
        {
            http.RequestServices.GetRequiredService<ILogger<PanelHistoryFilter>>()
                .LogWarning("Panel history unavailable ({Type}).", ex.GetType().Name);
        }
    }

    private static string Outcome(ActionExecutingContext context, ActionExecutedContext response)
    {
        if (response.Exception != null || response.Canceled ||
            response.Result is ForbidResult or ChallengeResult or StatusCodeResult { StatusCode: >= 400 }
                or ObjectResult { StatusCode: >= 400 } or JsonResult { StatusCode: >= 400 }) return "ناموفق";
        if (response.Result is JsonResult { Value: { } value } &&
            (value.GetType().GetProperty("success") ?? value.GetType().GetProperty("Success"))?.GetValue(value) is bool ok)
            return ok ? "موفق" : "ناموفق";
        if (context.Controller is Controller controller)
        {
            if (controller.TempData.Peek("ErrorMessage") != null) return "ناموفق";
            if (controller.TempData.Peek("SuccessMessage") != null) return "موفق";
        }
        return !context.ModelState.IsValid ? "ورودی نامعتبر" : "درخواست پردازش شد";
    }

    private static string Device(string agent)
    {
        var os = agent.Contains("Android") ? "اندروید" : agent.Contains("iPhone") || agent.Contains("iPad") ?
            "iOS" : agent.Contains("Windows") ? "ویندوز" : agent.Contains("Macintosh") ? "macOS" :
            agent.Contains("Linux") ? "لینوکس" : "نامشخص";
        var browser = agent.Contains("Edg/") ? "Edge" : agent.Contains("Firefox/") ? "Firefox" :
            agent.Contains("Chrome/") ? "Chrome" : agent.Contains("Safari/") ? "Safari" : "";
        return (os + " " + browser).Trim();
    }

    private static string Label(string controller, string action) => (controller, action) switch
    {
        ("Role","Create") => "ایجاد نقش",
        ("Role","Edit") => "ویرایش نقش",
        ("Role","Delete") => "حذف نقش",
        ("AdminPermissions","ManagePermissions") => "ویرایش دسترسی‌های مدیر فروشگاه",
        ("Role","ManagePermissions") => "ویرایش مجوزهای نقش",
        ("Role","SetRoleStatus") => "تغییر وضعیت نقش",
        ("PanelProfile","SaveNotifications") => "تنظیم اعلان‌ها",
        ("PanelProfile","SaveProfile") => "ویرایش اطلاعات کاربری",
        ("PanelProfile","UploadProfileImage") => "تصویر پروفایل",
        ("Account","ChangePassword") => "تغییر گذرواژه",
        ("Account","Logout") => "خروج",
        _ => controller + " / " + action
    };
}
