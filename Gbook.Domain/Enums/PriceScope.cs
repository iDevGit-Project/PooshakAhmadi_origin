using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Domain.Enums
{
    public enum PriceScope
    {
        [Display(Name = "قیمت عمومی کالا")]
        Global = 1,

        [Display(Name = "قیمت اختصاصی انبار")]
        Warehouse = 2,

        [Display(Name = "قیمت اختصاصی کانال فروش")]
        SalesChannel = 3
    }
}
