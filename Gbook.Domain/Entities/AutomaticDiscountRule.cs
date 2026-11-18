using System;
using System.ComponentModel.DataAnnotations;
using Gbook.Domain.Entities;
using PooshakAhmadi.Domain.Enums;

namespace PooshakAhmadi.Domain.Entities
{
    public class AutomaticDiscountRule : BaseEntity
    {
        [Required, MaxLength(50)]
        public string Code { get; set; } = string.Empty;

        [Required, MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string? Description { get; set; }

        public AutomaticDiscountTarget Target { get; set; }
            = AutomaticDiscountTarget.AllProducts;

        public int? CategoryId { get; set; }
        public Category? Category { get; set; }
        public int? BrandId { get; set; }
        public Brand? Brand { get; set; }
        public int? ProductId { get; set; }
        public Product? Product { get; set; }
        public int? ProductVariantId { get; set; }
        public ProductVariant? ProductVariant { get; set; }

        public AutomaticDiscountInventoryScope InventoryScope { get; set; }
            = AutomaticDiscountInventoryScope.EligibleWarehouses;
        public int? WarehouseId { get; set; }
        public Warehouse? Warehouse { get; set; }

        public AutomaticDiscountCondition Condition { get; set; }
            = AutomaticDiscountCondition.RemainingQuantity;

        // فقط برای شرط تعداد مقادیر ویژگی (مثلاً سایز یا رنگ).
        public int? ProductAttributeId { get; set; }
        public ProductAttribute? ProductAttribute { get; set; }

        // آستانه تعداد یا درصد؛ شرط اجرا: مقدار واقعی <= Threshold.
        public decimal Threshold { get; set; }

        // مبنای ثابت شارژ برای شرط درصدی؛ فقط هدف محصول یا تنوع.
        public int? BaselineStock { get; set; }

        public AutomaticDiscountAction Action { get; set; }
            = AutomaticDiscountAction.PercentageDiscount;

        // درصد یا مبلغ؛ برای SellAtCost حتماً null است.
        public decimal? ActionValue { get; set; }

        // مجوز صریح مدیر؛ احراز دسترسی در لایه سرویس انجام می‌شود.
        public bool AllowBelowCost { get; set; }
        public int? BelowCostApprovedByUserId { get; set; }
        public ApplicationUser? BelowCostApprovedByUser { get; set; }
        public DateTime? BelowCostApprovedAt { get; set; }

        // SHA-256 of approved business terms; changed terms require new approval.
        [MaxLength(64)]
        public string? BelowCostApprovalFingerprint { get; set; }

        public AutomaticDiscountReplenishmentPolicy ReplenishmentPolicy { get; set; }
            = AutomaticDiscountReplenishmentPolicy.RestoreWhenConditionClears;

        // عدد کمتر = اولویت بالاتر. در تساوی: Id کوچک‌تر.
        [Range(1, int.MaxValue)]
        public int Priority { get; set; } = 100;

        public DateTime? StartsAt { get; set; }
        public DateTime? EndsAt { get; set; }

        public int? LastChangedByUserId { get; set; }
        public ApplicationUser? LastChangedByUser { get; set; }
    }
}
