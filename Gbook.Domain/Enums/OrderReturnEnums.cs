using System.ComponentModel.DataAnnotations;

namespace PooshakAhmadi.Domain.Enums;

public enum OrderReturnReason
{
    [Display(Name = "خطای فروشگاه")]
    StoreError = 1,
    [Display(Name = "انصراف مشتری")]
    CustomerCancellation = 2
}

public enum OrderReturnStatus
{
    [Display(Name = "در انتظار بررسی")]
    Pending = 1,
    [Display(Name = "تأییدشده")]
    Approved = 2,
    [Display(Name = "ردشده")]
    Rejected = 3,
    [Display(Name = "دریافت و بررسی شد")]
    Received = 4,
    [Display(Name = "استرداد تأیید شد")]
    RefundConfirmed = 5,
    [Display(Name = "بسته‌شده")]
    Closed = 6
}
