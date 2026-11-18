using System.ComponentModel.DataAnnotations;

namespace PooshakAhmadi.Domain.Enums
{
    public enum AutomaticDiscountTarget
    {
        [Display(Name = "تمام محصولات")]
        AllProducts = 1,

        [Display(Name = "دسته‌بندی")]
        Category = 2,

        [Display(Name = "برند")]
        Brand = 3,

        [Display(Name = "محصول")]
        Product = 4,

        [Display(Name = "تنوع کالا")]
        Variant = 5
    }
}
