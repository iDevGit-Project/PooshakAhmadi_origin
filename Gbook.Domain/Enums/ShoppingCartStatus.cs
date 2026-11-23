using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Domain.Enums
{
    public enum ShoppingCartStatus
    {
        [Display(Name = "فعال")]
        Active = 1,

        [Display(Name = "تبدیل‌شده به سفارش")]
        ConvertedToOrder = 2,

        [Display(Name = "رهاشده")]
        Abandoned = 3
    }
}
