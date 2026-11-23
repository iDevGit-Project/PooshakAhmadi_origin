using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Domain.Enums
{
    public enum OrderStatus
    {
        [Display(Name = "در انتظار پرداخت")]
        PendingPayment = 1,

        [Display(Name = "پرداخت‌شده")]
        Paid = 2,

        [Display(Name = "در حال پردازش")]
        Processing = 3,

        [Display(Name = "آماده ارسال")]
        ReadyToShip = 4,

        [Display(Name = "ارسال‌شده")]
        Shipped = 5,

        [Display(Name = "تحویل داده‌شده")]
        Delivered = 6,

        [Display(Name = "لغوشده")]
        Cancelled = 7,

        [Display(Name = "پرداخت ناموفق")]
        PaymentFailed = 8,

        [Display(Name = "منقضی‌شده")]
        Expired = 9
    }
}
