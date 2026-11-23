using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Domain.Enums
{
    public enum OrderPaymentStatus
    {
        [Display(Name = "پرداخت آغاز نشده")]
        NotStarted = 1,

        [Display(Name = "در انتظار پرداخت")]
        Pending = 2,

        [Display(Name = "در انتظار تأیید")]
        VerificationPending = 3,

        [Display(Name = "پرداخت موفق")]
        Paid = 4,

        [Display(Name = "پرداخت ناموفق")]
        Failed = 5,

        [Display(Name = "پرداخت لغوشده")]
        Cancelled = 6,

        [Display(Name = "نیازمند بررسی")]
        RequiresReview = 7,

        [Display(Name = "مستردشده")]
        Refunded = 8
    }
}
