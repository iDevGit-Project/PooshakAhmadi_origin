using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Domain.Enums
{
    public enum WarehouseCapacityUnit
    {
        [Display(Name = "عدد")]
        Piece = 1,

        [Display(Name = "کارتن")]
        Carton = 2,

        [Display(Name = "پالت")]
        Pallet = 3,

        [Display(Name = "متر مربع")]
        SquareMeter = 4,

        [Display(Name = "متر مکعب")]
        CubicMeter = 5
    }
}
