using System.ComponentModel.DataAnnotations;

namespace PooshakAhmadi.Domain.Enums
{
    public enum AutomaticDiscountInventoryScope
    {
        [Display(Name = "مجموع انبارهای واجد شرایط")]
        EligibleWarehouses = 1,

        [Display(Name = "انبار مشخص")]
        SingleWarehouse = 2
    }
}
