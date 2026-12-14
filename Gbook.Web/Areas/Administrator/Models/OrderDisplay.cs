using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using PooshakAhmadi.Domain.Enums;

namespace Gbook.Web.Areas.Administrator.Models;

internal static class OrderDisplay
{
    private static readonly TimeZoneInfo Iran = TimeZoneInfo.FindSystemTimeZoneById("Iran Standard Time");
    private static readonly CultureInfo Persian = CultureInfo.GetCultureInfo("fa-IR");

    public static string DateText(DateTime utc) =>
        Fa(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Iran)
            .ToString("yyyy/MM/dd  HH:mm", Persian));

    public static string Money(decimal amount) =>
        Fa(amount.ToString("#,0.############################", CultureInfo.InvariantCulture));

    public static string Fa(string text) => string.Concat(text.Select(c => c switch
    {
        >= '0' and <= '9' => (char)('۰' + c - '0'),
        ',' => '٬',
        '.' => '٫',
        _ => c
    }));
    public static string Label(Enum value) => value.GetType().GetField(value.ToString())?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? "نامشخص";
    public static string Badge(Enum value) => value switch
    {
        OrderStatus.Delivered or OrderPaymentStatus.Paid => "badge-light-success",
        OrderStatus.PendingPayment or OrderPaymentStatus.Pending or OrderPaymentStatus.VerificationPending
            or OrderPaymentStatus.RequiresReview => "badge-light-warning",
        OrderStatus.Expired or OrderStatus.PaymentFailed or OrderPaymentStatus.Failed => "badge-light-danger",
        OrderStatus.Paid or OrderStatus.Processing => "badge-light-primary",
        OrderStatus.ReadyToShip or OrderStatus.Shipped or OrderPaymentStatus.Refunded => "badge-light-info",
        _ => "badge-light-secondary"
    };
}
