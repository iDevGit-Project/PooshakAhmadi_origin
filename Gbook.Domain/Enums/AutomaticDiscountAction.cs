using System.ComponentModel.DataAnnotations;

namespace PooshakAhmadi.Domain.Enums
{
    public enum AutomaticDiscountAction
    {
        [Display(Name = "تخفیف درصدی")]
        PercentageDiscount = 1,

        [Display(Name = "تخفیف مبلغ ثابت")]
        FixedAmountDiscount = 2,

        [Display(Name = "قیمت نهایی ثابت")]
        FixedSalePrice = 3,

        [Display(Name = "فروش به بهای خرید")]
        SellAtCost = 4,

        [Display(Name = "درصد زیر بهای خرید")]
        BelowCostPercentage = 5
    }
}
