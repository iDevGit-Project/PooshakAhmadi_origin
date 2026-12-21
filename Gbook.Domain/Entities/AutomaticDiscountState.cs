using System;
using System.ComponentModel.DataAnnotations;
using Gbook.Domain.Entities;
using PooshakAhmadi.Domain.Enums;

namespace PooshakAhmadi.Domain.Entities
{
    // یک وضعیت جاری برای هر تنوع در محدوده قیمت عمومی یا انبار.
    // سوابق تغییرات در ProductPriceHistory ثبت می‌شوند.
    public class AutomaticDiscountState : BaseEntity
    {
        public int ProductVariantId { get; set; }
        public ProductVariant ProductVariant { get; set; } = null!;
        public int? WarehouseInventoryId { get; set; }
#nullable enable annotations
        public WarehouseInventory? WarehouseInventory { get; set; }
#nullable restore annotations
        public PriceScope PriceScope { get; set; } = PriceScope.Global;

        public int AutomaticDiscountRuleId { get; set; }
        public AutomaticDiscountRule AutomaticDiscountRule { get; set; } = null!;

        // مجزا از IsActive که وضعیت خود رکورد است.
        public bool IsApplied { get; set; }
        public bool IsManuallySuppressed { get; set; }

        public decimal BasePriceAtEvaluation { get; set; }
        public decimal? ManualDiscountedPriceAtEvaluation { get; set; }
        public bool? UsedCustomPriceAtEvaluation { get; set; }
        [MaxLength(64)]
#nullable enable annotations
        public string? DecisionFingerprint { get; set; }
#nullable restore annotations
        [MaxLength(200)]
#nullable enable annotations
        public string? AppliedRuleTitle { get; set; }
#nullable restore annotations
        public int? AppliedApprovalUserId { get; set; }
        public DateTime? AppliedApprovalAt { get; set; }
        public decimal? CostPriceAtEvaluation { get; set; }
        public decimal TriggerValue { get; set; }
        public decimal? AutomaticPrice { get; set; }
        public DateTime EvaluatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? AppliedAt { get; set; }
        public DateTime? ReleasedAt { get; set; }

        [MaxLength(1000)]
#nullable enable annotations
        public string? Reason { get; set; }
#nullable restore annotations
    }
}
