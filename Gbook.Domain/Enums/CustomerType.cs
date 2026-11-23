using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Domain.Enums
{
    public enum CustomerType
    {
        [Display(Name = "مشتری حقیقی")]
        Individual = 1,

        [Display(Name = "مشتری حقوقی")]
        Corporate = 2
    }
}
