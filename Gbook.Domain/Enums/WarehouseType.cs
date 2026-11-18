using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Domain.Enums
{
    public enum WarehouseType
    {
        [Display(Name = "انبار مرکزی")]
        Central = 1,

        [Display(Name = "انبار شعبه فروشگاه")]
        Branch = 2,

        [Display(Name = "انبار فروش اینترنتی")]
        OnlineFulfillment = 3,

        [Display(Name = "انبار کالاهای مرجوعی")]
        Returns = 4,

        [Display(Name = "انبار کالاهای معیوب")]
        Damaged = 5,

        [Display(Name = "انبار موقت")]
        Temporary = 6,

        [Display(Name = "سایر انبارها")]
        Other = 99
    }
}
