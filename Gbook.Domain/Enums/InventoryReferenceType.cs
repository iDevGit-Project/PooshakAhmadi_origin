using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PooshakAhmadi.Domain.Enums
{
    public enum InventoryReferenceType
    {
        [Display(Name = "بدون سند مرجع")]
        None = 0,

        [Display(Name = "ثبت دستی توسط مدیر")]
        Manual = 1,

        [Display(Name = "سفارش اینترنتی")]
        OnlineOrder = 2,

        [Display(Name = "فاکتور فروش حضوری")]
        InStoreInvoice = 3,

        [Display(Name = "فاکتور خرید")]
        PurchaseInvoice = 4,

        [Display(Name = "سند انتقال انبار")]
        WarehouseTransfer = 5,

        [Display(Name = "سند انبارگردانی")]
        Stocktaking = 6,

        [Display(Name = "سند اصلاح موجودی")]
        InventoryAdjustment = 7,

        [Display(Name = "سند رزرو موجودی")]
        InventoryReservation = 8,

        [Display(Name = "سند مرجوعی")]
        ReturnOrder = 9,

        [Display(Name = "تراکنش انبار")]
        InventoryTransaction = 10,

        [Display(Name = "ورود اطلاعات از اکسل")]
        ExcelImport = 11,

        [Display(Name = "عملیات گروهی")]
        BulkOperation = 12,

        [Display(Name = "عملیات سیستمی")]
        System = 13,

        [Display(Name = "سایر اسناد")]
        Other = 99
    }
}
