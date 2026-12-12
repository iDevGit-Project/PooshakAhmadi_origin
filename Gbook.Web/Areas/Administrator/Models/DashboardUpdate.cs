using System.Security.Claims;
using System.Text.Json;
using Gbook.Domain.Common;
using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models;

public sealed class DashboardUpdateInput
{
    [Required, StringLength(80, MinimumLength = 3)]
    public string Title { get; set; }
    [Required, StringLength(600, MinimumLength = 5)]
    public string Message { get; set; }
    [Required, RegularExpression("^(all|admin|super|developer)$")]
    public string Audience { get; set; }
}

public sealed record DashboardUpdate(Guid Id, DateTimeOffset Published, string Audience, string Title, string Message);

public sealed record DashboardBulletin(IReadOnlyList<DashboardUpdate> Items, bool ReadError)
{
    internal static string Folder(string root) => Path.Combine(root, "App_Data", "DashboardUpdates");

    internal IEnumerable<DashboardUpdate> ForNotification(ClaimsPrincipal user) =>
        user.IsInRole(SystemRoles.Developer) ? Items.Where(item => item.Audience == "developer") : Items;

    internal static DashboardBulletin Read(string directory, ClaimsPrincipal user)
    {
        if (!user.IsInRole(SystemRoles.Developer) && !user.IsInRole(SystemRoles.SuperAdmin) && !user.IsInRole(SystemRoles.Admin)) return new DashboardBulletin(Array.Empty<DashboardUpdate>(), false);
        var items = new List<DashboardUpdate>();
        var readError = false;
        var developer = user.IsInRole(SystemRoles.Developer);
        var audience = user.IsInRole(SystemRoles.SuperAdmin) ? "super" : "admin";
        try
        {
            foreach (var path in Directory.EnumerateFiles(directory, "*.json"))
            {
                if (!Guid.TryParseExact(Path.GetFileNameWithoutExtension(path), "N", out var id)) continue;
                try
                {
                    var item = JsonSerializer.Deserialize<DashboardUpdate>(System.IO.File.ReadAllText(path));
                    if (item == null || item.Id != id || item.Audience is not ("all" or "admin" or "super" or "developer")
                        || string.IsNullOrWhiteSpace(item.Title) || string.IsNullOrWhiteSpace(item.Message))
                    {
                        readError = true;
                        continue;
                    }
                    if (developer || item.Audience == "all" || item.Audience == audience) items.Add(item);
                }
                catch (FileNotFoundException) { /* Withdrawn during this request. */ }
                catch (JsonException) { readError = true; }
            }
        }
        catch (DirectoryNotFoundException) { /* No notices published yet. */ }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { readError = true; }
        return new DashboardBulletin(items.OrderByDescending(x => x.Published).ToArray(), readError);
    }
}
