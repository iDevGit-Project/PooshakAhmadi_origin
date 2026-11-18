using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Domain.Enums
{
    public enum WarehouseOperationalStatus
    {
        [Display(Name = "آماده بهره‌برداری")]
        Operational = 1,

        [Display(Name = "در حال انبارگردانی")]
        Stocktaking = 2,

        [Display(Name = "در حال تعمیر و نگهداری")]
        Maintenance = 3,

        [Display(Name = "توقف موقت عملیات")]
        Suspended = 4,

        [Display(Name = "تعطیل‌شده")]
        Closed = 5
    }
}
