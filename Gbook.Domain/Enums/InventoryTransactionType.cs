using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Domain.Enums
{
    public enum InventoryTransactionType
    {
        [Display(Name = "ثبت موجودی اولیه")]
        OpeningStock = 1,

        [Display(Name = "خرید از تأمین‌کننده")]
        PurchaseReceipt = 2,

        [Display(Name = "ورود کالا")]
        StockIn = 3,

        [Display(Name = "خروج کالا")]
        StockOut = 4,

        [Display(Name = "فروش حضوری")]
        InStoreSale = 5,

        [Display(Name = "فروش اینترنتی")]
        OnlineSale = 6,

        [Display(Name = "مرجوعی مشتری")]
        CustomerReturn = 7,

        [Display(Name = "مرجوعی به تأمین‌کننده")]
        SupplierReturn = 8,

        [Display(Name = "رزرو موجودی")]
        Reservation = 9,

        [Display(Name = "آزادسازی رزرو")]
        ReservationRelease = 10,

        [Display(Name = "قطعی کردن رزرو")]
        ReservationCommit = 11,

        [Display(Name = "انتقال کالا به انبار دیگر")]
        TransferOut = 12,

        [Display(Name = "دریافت کالا از انبار دیگر")]
        TransferIn = 13,

        [Display(Name = "خروج کالای معیوب")]
        DamagedStock = 14,

        [Display(Name = "کسری یا مفقودی کالا")]
        LostStock = 15,

        [Display(Name = "اصلاح افزایشی موجودی")]
        PositiveAdjustment = 16,

        [Display(Name = "اصلاح کاهشی موجودی")]
        NegativeAdjustment = 17,

        [Display(Name = "اصلاح موجودی ناشی از انبارگردانی")]
        StocktakingAdjustment = 18,

        [Display(Name = "سند جبرانی")]
        Reversal = 19,

        [Display(Name = "سایر عملیات")]
        Other = 99
    }
}
