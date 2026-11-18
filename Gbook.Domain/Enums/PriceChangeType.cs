using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Domain.Enums
{
    public enum PriceChangeType
    {
        [Display(Name = "ثبت قیمت اولیه")]
        InitialPrice = 1,

        [Display(Name = "تغییر دستی قیمت")]
        ManualUpdate = 2,

        [Display(Name = "افزایش درصدی قیمت")]
        PercentageIncrease = 3,

        [Display(Name = "کاهش درصدی قیمت")]
        PercentageDecrease = 4,

        [Display(Name = "افزایش مبلغ ثابت")]
        FixedAmountIncrease = 5,

        [Display(Name = "کاهش مبلغ ثابت")]
        FixedAmountDecrease = 6,

        [Display(Name = "تعیین قیمت ثابت")]
        FixedPrice = 7,

        [Display(Name = "اعمال تخفیف")]
        DiscountApplied = 8,

        [Display(Name = "حذف تخفیف")]
        DiscountRemoved = 9,

        [Display(Name = "اصلاح قیمت")]
        Correction = 10,

        [Display(Name = "ورود اطلاعات از اکسل")]
        ExcelImport = 11,

        [Display(Name = "بازگشت به قیمت عمومی")]
        RevertToGlobalPrice = 12,

        [Display(Name = "اعمال تخفیف خودکار")]
        AutomaticDiscountApplied = 13,

        [Display(Name = "تغییر تخفیف خودکار")]
        AutomaticDiscountUpdated = 14,

        [Display(Name = "پایان تخفیف خودکار")]
        AutomaticDiscountReleased = 15,

        // ==========================================
        // Sales Channel Pricing
        // ==========================================

        [Display(Name = "تغییر قیمت کانال فروش")]
        SalesChannelPriceUpdated = 16,

        [Display(Name = "فعال‌سازی قیمت اختصاصی کانال")]
        SalesChannelPriceEnabled = 17,

        [Display(Name = "بازگشت کانال فروش به قیمت عمومی")]
        SalesChannelPriceDisabled = 18,

        [Display(Name = "سایر تغییرات")]
        Other = 99
    }
}
