#nullable enable
using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using PooshakAhmadi.Domain.Enums;

namespace Gbook.Web.Areas.Administrator.Models;

public sealed class OrderFilters
{
    public string? SearchTerm { get; set; }
    public OrderStatus? Status { get; set; }
    public OrderPaymentStatus? PaymentStatus { get; set; }
    public string? FromDate { get; set; }
    public string? ToDate { get; set; }

    internal Dictionary<string, string> RouteValues()
    {
        var values = new Dictionary<string, string>();
        if (!string.IsNullOrWhiteSpace(SearchTerm)) values[nameof(SearchTerm)] = SearchTerm.Trim();
        if (Status.HasValue) values[nameof(Status)] = ((int)Status.Value).ToString(CultureInfo.InvariantCulture);
        if (PaymentStatus.HasValue) values[nameof(PaymentStatus)] = ((int)PaymentStatus.Value).ToString(CultureInfo.InvariantCulture);
        if (!string.IsNullOrWhiteSpace(FromDate)) values[nameof(FromDate)] = FromDate.Trim();
        if (!string.IsNullOrWhiteSpace(ToDate)) values[nameof(ToDate)] = ToDate.Trim();
        return values;
    }

    internal static string LatinDigits(string text) => string.Concat(text.Select(c => c switch
    {
        >= '۰' and <= '۹' => (char)('0' + c - '۰'),
        >= '٠' and <= '٩' => (char)('0' + c - '٠'),
        _ => c
    }));

    internal (DateTime? From, DateTime? To) ValidateRange(ModelStateDictionary state)
    {
        var from = ParseDate(FromDate, nameof(FromDate), state);
        var to = ParseDate(ToDate, nameof(ToDate), state);
        if (from > to)
            state.AddModelError(nameof(ToDate), "تاریخ پایان نباید پیش از تاریخ شروع باشد.");

        // The service uses inclusive UTC bounds. Convert each local midnight separately.
        var iran = TimeZoneInfo.FindSystemTimeZoneById("Iran Standard Time");
        DateTime Midnight(DateTime day)
        {
            while (iran.IsInvalidTime(day)) day = day.AddMinutes(1);
            return TimeZoneInfo.ConvertTimeToUtc(day, iran);
        }
        return (from.HasValue ? Midnight(from.Value) : null,
                to.HasValue ? Midnight(to.Value.AddDays(1)).AddTicks(-1) : null);
    }

    private static DateTime? ParseDate(string? input, string key, ModelStateDictionary state)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        var parts = LatinDigits(input.Trim()).Split('/');
        if (parts.Length == 3 && parts[0].Length == 4 &&
            parts.Skip(1).All(p => p.Length is 1 or 2) && parts.All(p => p.All(char.IsAsciiDigit)))
        {
            try
            {
                var calendar = new PersianCalendar();
                var date = calendar.ToDateTime(int.Parse(parts[0], CultureInfo.InvariantCulture),
                    int.Parse(parts[1], CultureInfo.InvariantCulture), int.Parse(parts[2], CultureInfo.InvariantCulture), 0, 0, 0, 0);
                if (date < DateTime.MaxValue.Date) return date;
            }
            catch (ArgumentOutOfRangeException) { /* Invalid Persian month or day, including leap years. */ }
        }
        state.AddModelError(key, "تاریخ شمسی معتبر وارد کنید، مانند ۱۴۰۵/۰۹/۲۳.");
        return null;
    }
}
