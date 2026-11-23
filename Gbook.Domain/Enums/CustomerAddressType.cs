using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Domain.Enums
{
    public enum CustomerAddressType
    {
        [Display(Name = "منزل")]
        Home = 1,

        [Display(Name = "محل کار")]
        Work = 2,

        [Display(Name = "سایر")]
        Other = 99
    }
}
