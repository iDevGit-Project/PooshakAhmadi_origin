#nullable enable
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Gbook.Domain.Context;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace PooshakAhmadi.Infrastructure.Payments;

// One scoped snapshot shared by the panel and gateway. Never serialize this service into a view.
public sealed class ZarinPalSettings
{
    private sealed record Saved(Guid Revision, bool Enabled, string? Merchant, string? Callback);
    private readonly IDataProtector protector;
    private readonly string path;
    private readonly ZarinPalOptions defaults;
    private readonly Saved saved;
    internal ZarinPalOptions Current { get; }
    public Guid Revision => saved.Revision;
    public bool Readable { get; }
    public bool Enabled => Current.Enabled;
    public bool HasMerchant => ValidMerchant(Current.MerchantId);
    public string? Callback => ValidCallback(Current.CallbackUrl) ? Current.CallbackUrl : null;

    public ZarinPalSettings(IOptions<ZarinPalOptions> options, IDataProtectionProvider provider, ApplicationDbContext db)
    {
        defaults = options.Value;
        var connection = db.Database.GetDbConnection();
        var scope = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            $"{connection.DataSource}|{connection.Database}|Sandbox")));
        protector = provider.CreateProtector("PooshakAhmadi.ZarinPal.Settings.v1", scope);
        var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        path = Path.Combine(root, "PooshakAhmadi", "Payments", scope + ".protected");
        saved = new(Guid.Empty, false, null, null);
        Current = new() { IsSandbox = defaults.IsSandbox };
        if (!defaults.IsSandbox || !Path.IsPathFullyQualified(root)) return;
        try
        {
            saved = Read();
            Current = new()
            {
                Enabled = saved.Enabled, IsSandbox = true,
                MerchantId = saved.Merchant ?? defaults.MerchantId,
                CallbackUrl = saved.Callback ?? defaults.CallbackUrl
            };
            Readable = true;
        }
        catch (Exception ex) when (IsStorageError(ex))
        {
            // Fail closed. An unreadable override must not reactivate the configured gateway.
        }
    }

    private Saved Read()
    {
        try
        {
            var json = protector.Unprotect(File.ReadAllText(path));
            return JsonSerializer.Deserialize<Saved>(json) ?? throw new JsonException();
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return new(Guid.Empty, defaults.Enabled, null, null);
        }
    }

    private static bool IsStorageError(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or CryptographicException or JsonException or FormatException;

    internal static bool ValidMerchant(string? value) =>
        Guid.TryParseExact(value, "D", out var id) && id != Guid.Empty;

    private bool ValidCallback(string? value)
    {
        if (value is not { Length: > 0 and <= 512 } ||
            !Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps ||
            uri.UserInfo.Length != 0 || uri.Query.Length != 0 || uri.Fragment.Length != 0 ||
            !uri.AbsolutePath.EndsWith(ZarinPalGateway.CallbackPath, StringComparison.OrdinalIgnoreCase))
            return false;

        // Outside local development only the deployment-configured callback is trusted.
        return (uri.IsLoopback && uri.AbsolutePath == ZarinPalGateway.CallbackPath) ||
            string.Equals(value, defaults.CallbackUrl, StringComparison.Ordinal);
    }

    public string? Save(Guid revision, bool enable, string? merchant, string? callback)
    {
        if (!Readable || revision != Revision) return "تنظیمات تغییر کرده یا قابل خواندن نیست. صفحه را دوباره باز کنید.";
        if (merchant != null && !ValidMerchant(merchant)) return "شناسه پذیرنده باید یک UUID معتبر و غیرصفر باشد.";
        if (callback != null && !ValidCallback(callback)) return "نشانی بازگشت باید نشانی محلی HTTPS یا نشانی مورد اعتماد برنامه باشد.";
        if (enable && (!ValidMerchant(merchant ?? Current.MerchantId) || !ValidCallback(callback ?? Current.CallbackUrl)))
            return "برای فعال‌سازی، شناسه پذیرنده و نشانی بازگشت معتبر لازم است.";

        var next = new Saved(Guid.NewGuid(), enable, merchant ?? saved.Merchant, callback ?? saved.Callback);
        var temp = path + "." + next.Revision.ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var gate = File.Open(path + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
            if (Read().Revision != revision) return "تنظیمات هم‌زمان تغییر کرد. صفحه را تازه کنید.";
            File.WriteAllText(temp, protector.Protect(JsonSerializer.Serialize(next)));
            File.Move(temp, path, overwrite: true);
            return null;
        }
        catch (Exception ex) when (IsStorageError(ex))
        {
            return "ذخیره امن تنظیمات انجام نشد. دسترسی به پوشه و کلیدهای حفاظت داده را بررسی کنید.";
        }
    }
}
