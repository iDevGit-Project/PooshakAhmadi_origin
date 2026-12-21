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
#nullable enable annotations
        public string? Description { get; set; }
#nullable restore annotations

        public AutomaticDiscountTarget Target { get; set; }
            = AutomaticDiscountTarget.AllProducts;

        public int? CategoryId { get; set; }
#nullable enable annotations
        public Category? Category { get; set; }
#nullable restore annotations
        public int? BrandId { get; set; }
#nullable enable annotations
        public Brand? Brand { get; set; }
#nullable restore annotations
        public int? ProductId { get; set; }
#nullable enable annotations
        public Product? Product { get; set; }
#nullable restore annotations
        public int? ProductVariantId { get; set; }
#nullable enable annotations
        public ProductVariant? ProductVariant { get; set; }
#nullable restore annotations

        public AutomaticDiscountInventoryScope InventoryScope { get; set; }
            = AutomaticDiscountInventoryScope.EligibleWarehouses;
        public int? WarehouseId { get; set; }
#nullable enable annotations
        public Warehouse? Warehouse { get; set; }
#nullable restore annotations

        public AutomaticDiscountCondition Condition { get; set; }
            = AutomaticDiscountCondition.RemainingQuantity;

        // فقط برای شرط تعداد مقادیر ویژگی (مثلاً سایز یا رنگ).
        public int? ProductAttributeId { get; set; }
#nullable enable annotations
        public ProductAttribute? ProductAttribute { get; set; }
#nullable restore annotations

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
#nullable enable annotations
        public ApplicationUser? BelowCostApprovedByUser { get; set; }
#nullable restore annotations
        public DateTime? BelowCostApprovedAt { get; set; }

        // SHA-256 of approved business terms; changed terms require new approval.
        [MaxLength(64)]
#nullable enable annotations
        public string? BelowCostApprovalFingerprint { get; set; }
#nullable restore annotations

        public AutomaticDiscountReplenishmentPolicy ReplenishmentPolicy { get; set; }
            = AutomaticDiscountReplenishmentPolicy.RestoreWhenConditionClears;

        // عدد کمتر = اولویت بالاتر. در تساوی: Id کوچک‌تر.
        [Range(1, int.MaxValue)]
        public int Priority { get; set; } = 100;

        public DateTime? StartsAt { get; set; }
        public DateTime? EndsAt { get; set; }

        public int? LastChangedByUserId { get; set; }
#nullable enable annotations
        public ApplicationUser? LastChangedByUser { get; set; }
#nullable restore annotations
    }
}
