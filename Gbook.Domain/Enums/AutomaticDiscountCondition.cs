using System.ComponentModel.DataAnnotations;

namespace PooshakAhmadi.Domain.Enums
{
    public enum AutomaticDiscountCondition
    {
        [Display(Name = "تعداد باقی‌مانده")]
        RemainingQuantity = 1,

        [Display(Name = "تعداد مقادیر ویژگی باقی‌مانده")]
        RemainingAttributeValues = 2,

        [Display(Name = "درصد موجودی باقی‌مانده")]
        RemainingStockPercentage = 3
    }
}
