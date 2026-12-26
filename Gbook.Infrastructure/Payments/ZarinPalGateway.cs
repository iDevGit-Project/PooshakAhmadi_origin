#nullable enable
using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using PooshakAhmadi.Application.Payments;

namespace PooshakAhmadi.Infrastructure.Payments;

public sealed class ZarinPalOptions
{
    public bool Enabled { get; set; }
    public bool IsSandbox { get; set; } = true;
    public string? MerchantId { get; set; }
    public string? CallbackUrl { get; set; }
}

public sealed class ZarinPalGateway(HttpClient client, ZarinPalSettings configuration) : IPaymentGateway
{
    public const string GatewayName = "ZarinPal";
    public const string CallbackPath = "/payment/zarinpal/callback";
    private readonly ZarinPalOptions settings = configuration.Current;
    public string Name => GatewayName;
    public bool IsSandbox => settings.IsSandbox;
    public bool CanReconcile { get; } = configuration.Current.IsSandbox && configuration.HasMerchant;
    public bool CanRequest { get; } = configuration.Current.IsSandbox && configuration.Enabled &&
        configuration.HasMerchant && configuration.Callback != null;

    private string Host => IsSandbox ? "https://sandbox.zarinpal.com" : "https://payment.zarinpal.com";

    public Task<GatewayResult> RequestAsync(long amountRial, string description, CancellationToken ct = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amountRial);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        if (!CanRequest)
            return Task.FromResult(new GatewayResult(GatewayOutcome.NotConfigured));

        return SendAsync("request", new
        {
            merchant_id = settings.MerchantId,
            amount = amountRial,
            currency = "IRR",
            callback_url = settings.CallbackUrl,
            description
        }, ct);
    }

    public Task<GatewayResult> VerifyAsync(string authority, long amountRial, CancellationToken ct = default)
    {
        ValidateAuthority(authority);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amountRial);
        return SendAsync("verify", new { merchant_id = settings.MerchantId, authority, amount = amountRial }, ct);
    }

    public Task<GatewayResult> InquireAsync(string authority, CancellationToken ct = default)
    {
        ValidateAuthority(authority);
        return SendAsync("inquiry", new { merchant_id = settings.MerchantId, authority }, ct);
    }

    public static bool IsAuthority(string? value) =>
        value is { Length: 36 } && value.All(char.IsAsciiLetterOrDigit);

    private static void ValidateAuthority(string authority)
    {
        if (!IsAuthority(authority))
            throw new ArgumentException("Invalid ZarinPal authority.", nameof(authority));
    }

    private async Task<GatewayResult> SendAsync(string operation, object payload, CancellationToken ct)
    {
        if (!CanReconcile || (operation == "request" && !CanRequest))
            return new(GatewayOutcome.NotConfigured);

        // Never retry a POST automatically. A timeout may occur after the gateway processed it.
        try
        {
            using var response = await client.PostAsJsonAsync($"{Host}/pg/v4/payment/{operation}.json", payload, ct);
            if ((int)response.StatusCode >= 500)
                return new(GatewayOutcome.Uncertain);

            using var document = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(ct));
            var root = document.RootElement;
            var error = Number(Field(root, "errors"), "code");
            if (error is < 0)
                return new(operation == "request" ? GatewayOutcome.Rejected : GatewayOutcome.Uncertain, error);

            var data = Field(root, "data");
            var code = Number(data, "code");
            if (!response.IsSuccessStatusCode || code is not (100 or 101))
                return new(GatewayOutcome.Uncertain, code);

            if (operation == "inquiry" && code == 100 && Text(data, "status", 32) is { } status)
                return new(GatewayOutcome.InquiryReceived, code, Status: status);

            var fee = long.TryParse(Text(data, "fee", 19), NumberStyles.None, CultureInfo.InvariantCulture, out var value)
                ? value : (long?)null;
            var feeType = Text(data, "fee_type", 32);
            if (operation == "request" && code == 100)
            {
                var authority = Text(data, "authority", 36);
                if (IsAuthority(authority))
                    return new(GatewayOutcome.RedirectReady, code, authority,
                        new Uri($"{Host}/pg/StartPay/{authority}"), Fee: fee, FeeType: feeType);
            }

            if (operation == "verify")
            {
                var reference = Text(data, "ref_id", 100);
                if (string.IsNullOrEmpty(reference) || !reference.All(char.IsAsciiDigit) || reference.All(c => c == '0'))
                    return new(GatewayOutcome.Uncertain, code);

                var pan = Text(data, "card_pan", 32);
                if (pan is null || !pan.Contains('*') || pan.Count(char.IsAsciiDigit) > 10 ||
                    !pan.All(c => char.IsAsciiDigit(c) || c == '*'))
                    pan = null;

                return new(code == 100 ? GatewayOutcome.Verified : GatewayOutcome.AlreadyVerified,
                    code, RefId: reference, Fee: fee, FeeType: feeType, CardPan: pan, CardHash: Text(data, "card_hash", 128));
            }

            return new(GatewayOutcome.Uncertain, code);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return new(GatewayOutcome.Uncertain);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or IOException)
        {
            return new(GatewayOutcome.Uncertain);
        }
    }

    private static JsonElement Field(JsonElement obj, string key) =>
        obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(key, out var field) ? field : default;

    private static string? Text(JsonElement obj, string key, int limit)
    {
        var field = Field(obj, key);
        if (field.ValueKind is not (JsonValueKind.String or JsonValueKind.Number))
            return null;
        var text = field.ToString();
        return !string.IsNullOrWhiteSpace(text) && text.Length <= limit ? text : null;
    }

    private static int? Number(JsonElement obj, string key) =>
        int.TryParse(Text(obj, key, 11), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var code)
            ? code : null;
}
