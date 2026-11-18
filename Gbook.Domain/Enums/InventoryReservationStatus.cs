using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Domain.Enums
{
    public enum InventoryReservationStatus
    {
        [Display(Name = "رزرو فعال")]
        Active = 1,

        [Display(Name = "رزرو قطعی‌شده")]
        Committed = 2,

        [Display(Name = "رزرو آزادشده")]
        Released = 3,

        [Display(Name = "رزرو منقضی‌شده")]
        Expired = 4,

        [Display(Name = "رزرو لغوشده")]
        Cancelled = 5
    }
}
