using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;

namespace Gbook.Web.Areas.Administrator.Models;

public sealed record PanelEvent(DateTimeOffset At, int Actor, string Operation, string Status,
    string Address, string Device, string Target)
{
    public string Location => !IPAddress.TryParse(Address, out var ip) ? "نامشخص" :
        IPAddress.IsLoopback(ip) ? "محلی" : ip.IsIPv6LinkLocal ||
        ip.IsIPv6UniqueLocal || (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork &&
        (ip.GetAddressBytes() is [10, ..] or [192, 168, ..] or [172, >= 16 and <= 31, ..]))
        ? "شبکهٔ خصوصی" : "مکان نامشخص";

    public string LocalTime
    {
        get
        {
            var local = TimeZoneInfo.ConvertTime(At, TimeZoneInfo.FindSystemTimeZoneById("Asia/Tehran")).DateTime;
            var pc = new PersianCalendar();
            return PanelReport.Fa($"{pc.GetYear(local):0000}/{pc.GetMonth(local):00}/{pc.GetDayOfMonth(local):00} {local:HH:mm:ss}");
        }
    }
}

public sealed class PanelReport
{
    public static string Fa(string value) =>
        new(value.Select(c => c is >= '0' and <= '9' ? (char)('۰' + c - '0') : c).ToArray());
    public bool Login { get; init; }
    public bool Incomplete { get; init; }
    public List<PanelEvent> Rows { get; init; } = new();
    public Dictionary<int,string> Users { get; set; } = new();
    public int Page { get; init; } = 1;
    public int Pages { get; init; } = 1;
    public int Total { get; init; }
}

// Private, bounded history for a single local deployment. Never store request bodies or raw URLs.
internal static class PanelHistory
{
    private static readonly object Gate = new();
    private const int Limit = 500;
    private const int PageSize = 15;

    private static (string Path, IDataProtector Protector) Store(IServiceProvider services, bool login)
    {
        var root = services.GetRequiredService<IWebHostEnvironment>().ContentRootPath;
        var name = login ? "logins" : "operations";
        return (Path.Combine(root, "App_Data", "PanelHistory", name + ".log"),
            services.GetRequiredService<IDataProtectionProvider>().CreateProtector("PanelHistory.v1." + name));
    }

    internal static void Record(IServiceProvider services, bool login, PanelEvent entry)
    {
        var (path, protector) = Store(services, login);
        var encrypted = protector.Protect(JsonSerializer.Serialize(entry));
        lock (Gate)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var prior = File.Exists(path) ? File.ReadAllLines(path) : Array.Empty<string>();
            var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllLines(temp, prior.TakeLast(Limit - 1).Append(encrypted));
                File.Move(temp, path, true);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }

    internal static PanelReport Read(IServiceProvider services, bool login, int page)
    {
        var (path, protector) = Store(services, login);
        bool incomplete = false;
        var rows = new List<PanelEvent>();
        try
        {
            string[] lines;
            lock (Gate) lines = File.Exists(path) ? File.ReadAllLines(path) : Array.Empty<string>();
            foreach (var line in lines.Reverse())
            {
                try
                {
                    var row = JsonSerializer.Deserialize<PanelEvent>(protector.Unprotect(line));
                    if (row != null) rows.Add(row);
                }
                catch (Exception ex) when (ex is CryptographicException or JsonException or FormatException)
                { incomplete = true; }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { incomplete = true; }
        var pages = Math.Max(1, (rows.Count + PageSize - 1) / PageSize);
        page = Math.Clamp(page, 1, pages);
        return new PanelReport { Login = login, Incomplete = incomplete, Page = page, Pages = pages,
            Total = rows.Count, Rows = rows.Skip((page - 1) * PageSize).Take(PageSize).ToList() };
    }
}
