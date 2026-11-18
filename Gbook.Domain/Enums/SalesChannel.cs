using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Domain.Enums
{
    public enum SalesChannel
    {
        [Display(Name = "فروش نقدی")]
        Cash = 1,

        [Display(Name = "فروش اقساطی اسنپ‌پی")]
        SnappPay = 2
    }
}
