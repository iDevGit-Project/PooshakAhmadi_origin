#nullable enable
using Gbook.Domain.Entities;
using PooshakAhmadi.Domain.Enums;

namespace Gbook.Web.Areas.Administrator.Models;

public sealed record PaymentList(OrderFilters Filters, PaymentTransactionStatus? State,
    bool? Sandbox, int PageNumber, int Total, IReadOnlyList<PaymentTransaction> Items, bool Ready);

public sealed record PaymentDetails(PaymentTransaction Payment, bool CanInquire);
public sealed record GatewayStatusView(bool Enabled, bool Sandbox, bool Configured, bool SchemaReady,
    bool Readable, bool HasMerchant, Guid Revision, string? Callback);

internal static class PaymentDisplay
{
    public static bool NeedsReview(PaymentTransaction p) =>
        p.Status == PaymentTransactionStatus.RequiresReview ||
        (p.Status == PaymentTransactionStatus.Redirected && p.CallbackStatus == "NOK" && p.FinalizedAt == null);

    public static PaymentTransactionStatus DisplayState(PaymentTransaction p) =>
        NeedsReview(p) ? PaymentTransactionStatus.RequiresReview : p.Status;

    public static string Status(PaymentTransactionStatus value) => value switch
    {
        PaymentTransactionStatus.Created => "ایجادشده",
        PaymentTransactionStatus.Requesting => "درخواست درگاه",
        PaymentTransactionStatus.Redirected => "هدایت به درگاه",
        PaymentTransactionStatus.VerificationPending => "در انتظار تأیید",
        PaymentTransactionStatus.Verifying => "در حال تأیید",
        PaymentTransactionStatus.Verified => "تأیید درگاه",
        PaymentTransactionStatus.Completed => "تکمیل‌شده",
        PaymentTransactionStatus.Failed => "ناموفق",
        PaymentTransactionStatus.Cancelled => "لغوشده",
        PaymentTransactionStatus.Expired => "منقضی",
        PaymentTransactionStatus.RequiresReview => "نیازمند بررسی",
        PaymentTransactionStatus.Reversed => "برگشت‌خورده",
        _ => "نامشخص"
    };

    public static string Color(PaymentTransactionStatus value) => value switch
    {
        PaymentTransactionStatus.Completed => "success",
        PaymentTransactionStatus.RequiresReview => "warning",
        PaymentTransactionStatus.Failed or PaymentTransactionStatus.Reversed => "danger",
        PaymentTransactionStatus.Expired or PaymentTransactionStatus.Cancelled => "dark",
        _ => "primary"
    };

    public static string Event(PaymentTransactionEventType value) => value switch
    {
        PaymentTransactionEventType.Created => "ایجاد تراکنش",
        PaymentTransactionEventType.RequestSent => "ارسال درخواست",
        PaymentTransactionEventType.AuthorityIssued => "دریافت شناسه درگاه",
        PaymentTransactionEventType.Redirected => "هدایت به درگاه",
        PaymentTransactionEventType.CallbackReceived => "بازگشت از درگاه",
        PaymentTransactionEventType.VerificationRequested => "درخواست تأیید",
        PaymentTransactionEventType.VerificationResult => "پاسخ تأیید",
        PaymentTransactionEventType.Verified => "تأیید پرداخت",
        PaymentTransactionEventType.StockCommitted => "قطعی شدن موجودی",
        PaymentTransactionEventType.StockReleased => "آزادسازی رزرو",
        PaymentTransactionEventType.Completed => "نهایی شدن سفارش",
        PaymentTransactionEventType.Failed => "شکست پرداخت",
        PaymentTransactionEventType.Cancelled => "لغو",
        PaymentTransactionEventType.Expired => "انقضا",
        PaymentTransactionEventType.InquiryRequested => "درخواست استعلام",
        PaymentTransactionEventType.InquiryResult => "پاسخ استعلام",
        PaymentTransactionEventType.ReviewRequired => "پیگیری و بررسی",
        PaymentTransactionEventType.Recovered => "بازیابی",
        PaymentTransactionEventType.DuplicateCallback => "بازگشت تکراری",
        PaymentTransactionEventType.Reversed => "برگشت تراکنش",
        _ => "نامشخص"
    };
}
