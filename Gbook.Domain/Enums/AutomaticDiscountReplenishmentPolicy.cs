using System.ComponentModel.DataAnnotations;

namespace PooshakAhmadi.Domain.Enums
{
    public enum AutomaticDiscountReplenishmentPolicy
    {
        [Display(Name = "بازگشت پس از رفع شرط")]
        RestoreWhenConditionClears = 1,

        [Display(Name = "حفظ تا لغو توسط مدیر")]
        KeepUntilManagerRelease = 2
    }
}
