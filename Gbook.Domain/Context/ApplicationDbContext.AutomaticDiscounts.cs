using System;
using System.Linq;
using Gbook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Domain.Entities;
using PooshakAhmadi.Domain.Enums;

namespace Gbook.Domain.Context
{
    public partial class ApplicationDbContext
    {
        public DbSet<AutomaticDiscountRule> AutomaticDiscountRules { get; set; } = null!;
        public DbSet<AutomaticDiscountState> AutomaticDiscountStates { get; set; } = null!;

        private static void ConfigureAutomaticDiscounts(ModelBuilder builder)
        {
            builder.Entity<AutomaticDiscountRule>(e =>
            {
                e.ToTable("AutomaticDiscountRules", t =>
                {
                    t.HasCheckConstraint("CK_AutoRules_Code", "LEN(LTRIM(RTRIM([Code]))) > 0");
                    t.HasCheckConstraint("CK_AutoRules_Target", "([Target] = 1 AND [CategoryId] IS NULL AND [BrandId] IS NULL AND [ProductId] IS NULL AND [ProductVariantId] IS NULL) OR ([Target] = 2 AND [CategoryId] IS NOT NULL AND [BrandId] IS NULL AND [ProductId] IS NULL AND [ProductVariantId] IS NULL) OR ([Target] = 3 AND [CategoryId] IS NULL AND [BrandId] IS NOT NULL AND [ProductId] IS NULL AND [ProductVariantId] IS NULL) OR ([Target] = 4 AND [CategoryId] IS NULL AND [BrandId] IS NULL AND [ProductId] IS NOT NULL AND [ProductVariantId] IS NULL) OR ([Target] = 5 AND [CategoryId] IS NULL AND [BrandId] IS NULL AND [ProductId] IS NULL AND [ProductVariantId] IS NOT NULL)");
                    t.HasCheckConstraint("CK_AutoRules_InventoryScope", "([InventoryScope] = 1 AND [WarehouseId] IS NULL) OR ([InventoryScope] = 2 AND [WarehouseId] IS NOT NULL)");
                    t.HasCheckConstraint("CK_AutoRules_Condition", "([Condition] = 1 AND [ProductAttributeId] IS NULL AND [BaselineStock] IS NULL AND [Threshold] BETWEEN 1 AND 2147483647 AND [Threshold] = FLOOR([Threshold])) OR ([Condition] = 2 AND [Target] <> 5 AND [ProductAttributeId] IS NOT NULL AND [BaselineStock] IS NULL AND [Threshold] BETWEEN 1 AND 2147483647 AND [Threshold] = FLOOR([Threshold])) OR ([Condition] = 3 AND [Target] IN (4, 5) AND [ProductAttributeId] IS NULL AND [BaselineStock] IS NOT NULL AND [BaselineStock] > 0 AND [Threshold] > 0 AND [Threshold] <= 100)");
                    t.HasCheckConstraint("CK_AutoRules_Action", "([Action] IN (1, 5) AND [ActionValue] IS NOT NULL AND [ActionValue] > 0 AND [ActionValue] < 100) OR ([Action] IN (2, 3) AND [ActionValue] IS NOT NULL AND [ActionValue] > 0) OR ([Action] = 4 AND [ActionValue] IS NULL)");
                    t.HasCheckConstraint("CK_AutoRules_Approval", "([AllowBelowCost] = 0 AND [BelowCostApprovedByUserId] IS NULL AND [BelowCostApprovedAt] IS NULL AND [BelowCostApprovalFingerprint] IS NULL) OR ([AllowBelowCost] = 1 AND [BelowCostApprovedByUserId] IS NOT NULL AND [BelowCostApprovedAt] IS NOT NULL AND [BelowCostApprovalFingerprint] IS NOT NULL AND LEN([BelowCostApprovalFingerprint]) = 64)");
                    t.HasCheckConstraint("CK_AutoRules_Policy", "[ReplenishmentPolicy] IN (1, 2) AND [Priority] >= 1");
                    t.HasCheckConstraint("CK_AutoRules_Dates", "[StartsAt] IS NULL OR [EndsAt] IS NULL OR [EndsAt] > [StartsAt]");
                });
                e.HasIndex(x => x.Code).IsUnique();
                e.HasIndex(x => new { x.IsDeleted, x.IsActive, x.Priority });
                e.Property(x => x.Threshold).HasPrecision(18, 2);
                e.Property(x => x.ActionValue).HasPrecision(18, 2);
                e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Brand).WithMany().HasForeignKey(x => x.BrandId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.ProductVariant).WithMany().HasForeignKey(x => x.ProductVariantId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.ProductAttribute).WithMany().HasForeignKey(x => x.ProductAttributeId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.BelowCostApprovedByUser).WithMany().HasForeignKey(x => x.BelowCostApprovedByUserId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.LastChangedByUser).WithMany().HasForeignKey(x => x.LastChangedByUserId).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<AutomaticDiscountState>(e =>
            {
                e.ToTable("AutomaticDiscountStates", t =>
                {
                    t.HasCheckConstraint("CK_AutoStates_Scope", "([PriceScope] = 1 AND [WarehouseInventoryId] IS NULL) OR ([PriceScope] = 2 AND [WarehouseInventoryId] IS NOT NULL)");
                    t.HasCheckConstraint("CK_AutoStates_Values", "[BasePriceAtEvaluation] >= 0 AND ([CostPriceAtEvaluation] IS NULL OR [CostPriceAtEvaluation] >= 0) AND [TriggerValue] >= 0");
                    t.HasCheckConstraint("CK_AutoStates_Application", "([IsApplied] = 1 AND [IsManuallySuppressed] = 0 AND [AutomaticPrice] IS NOT NULL AND [AutomaticPrice] >= 0 AND [AutomaticPrice] < [BasePriceAtEvaluation] AND [AppliedAt] IS NOT NULL AND [ReleasedAt] IS NULL) OR ([IsApplied] = 0 AND [AutomaticPrice] IS NULL)");
                    t.HasCheckConstraint("CK_AutoStates_ManualDiscount", "[ManualDiscountedPriceAtEvaluation] IS NULL OR ([ManualDiscountedPriceAtEvaluation] >= 0 AND [ManualDiscountedPriceAtEvaluation] <= [BasePriceAtEvaluation])");
                    t.HasCheckConstraint("CK_AutoStates_ApprovalSnapshot", "([AppliedApprovalUserId] IS NULL AND [AppliedApprovalAt] IS NULL) OR ([AppliedApprovalUserId] IS NOT NULL AND [AppliedApprovalAt] IS NOT NULL)");
                    t.HasCheckConstraint("CK_AutoStates_RecordStatus", "[IsDeleted] = 0 AND [IsActive] = 1");
                });
                e.HasOne(x => x.ProductVariant).WithMany().HasForeignKey(x => x.ProductVariantId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.WarehouseInventory).WithMany().HasForeignKey(x => new { x.WarehouseInventoryId, x.ProductVariantId }).HasPrincipalKey(x => new { x.Id, x.ProductVariantId }).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.AutomaticDiscountRule).WithMany().HasForeignKey(x => x.AutomaticDiscountRuleId).OnDelete(DeleteBehavior.Restrict);
                // SQL Server: separate filtered unique indexes for global and warehouse states.
                e.HasIndex(x => x.ProductVariantId).IsUnique().HasFilter("[PriceScope] = 1").HasDatabaseName("UX_AutoStates_Global");
                e.HasIndex(x => x.WarehouseInventoryId).IsUnique().HasFilter("[PriceScope] = 2").HasDatabaseName("UX_AutoStates_Warehouse");
                e.HasIndex(x => new { x.AutomaticDiscountRuleId, x.IsApplied });
                e.Property(x => x.BasePriceAtEvaluation).HasPrecision(18, 2);
                e.Property(x => x.ManualDiscountedPriceAtEvaluation).HasPrecision(18, 2);
                e.Property(x => x.CostPriceAtEvaluation).HasPrecision(18, 2);
                e.Property(x => x.TriggerValue).HasPrecision(18, 2);
                e.Property(x => x.AutomaticPrice).HasPrecision(18, 2);
            });

            builder.Entity<ProductPriceHistory>(e =>
            {
                e.HasOne(x => x.AutomaticDiscountRule).WithMany().HasForeignKey(x => x.AutomaticDiscountRuleId).OnDelete(DeleteBehavior.Restrict);
                e.Property(x => x.OldAutomaticPrice).HasPrecision(18, 2);
                e.Property(x => x.NewAutomaticPrice).HasPrecision(18, 2);
                e.Property(x => x.OldResolvedPrice).HasPrecision(18, 2);
                e.Property(x => x.NewResolvedPrice).HasPrecision(18, 2);
                e.Property(x => x.AutomaticCostSnapshot).HasPrecision(18, 2);
                e.Property(x => x.AutomaticTriggerSnapshot).HasPrecision(18, 2);
                e.ToTable("ProductPriceHistories", t =>
                {
                    t.HasCheckConstraint("CK_PriceHistory_AutomaticValues", "([OldAutomaticPrice] IS NULL OR [OldAutomaticPrice] >= 0) AND ([NewAutomaticPrice] IS NULL OR [NewAutomaticPrice] >= 0) AND ([OldResolvedPrice] IS NULL OR [OldResolvedPrice] >= 0) AND ([NewResolvedPrice] IS NULL OR [NewResolvedPrice] >= 0) AND ([AutomaticCostSnapshot] IS NULL OR [AutomaticCostSnapshot] >= 0) AND ([AutomaticTriggerSnapshot] IS NULL OR [AutomaticTriggerSnapshot] >= 0)");
                    t.HasCheckConstraint("CK_PriceHistory_AutomaticEvent", "[ChangeType] NOT IN (13, 14, 15) OR ([AutomaticDiscountRuleId] IS NOT NULL AND [AutomaticDiscountRuleTitle] IS NOT NULL AND [OldResolvedPrice] IS NOT NULL AND [NewResolvedPrice] IS NOT NULL AND (([ChangeType] = 13 AND [OldAutomaticPrice] IS NULL AND [NewAutomaticPrice] IS NOT NULL) OR ([ChangeType] = 14 AND [OldAutomaticPrice] IS NOT NULL AND [NewAutomaticPrice] IS NOT NULL) OR ([ChangeType] = 15 AND [OldAutomaticPrice] IS NOT NULL AND [NewAutomaticPrice] IS NULL)))");
                    t.HasCheckConstraint("CK_PriceHistory_AutomaticApproval", "([AutomaticBelowCostAllowed] = 1 AND [BelowCostApprovalUserId] IS NOT NULL AND [BelowCostApprovalAt] IS NOT NULL) OR (([AutomaticBelowCostAllowed] IS NULL OR [AutomaticBelowCostAllowed] = 0) AND [BelowCostApprovalUserId] IS NULL AND [BelowCostApprovalAt] IS NULL)");
                });
            });
        }

        private void ProtectAutomaticDiscountStates()
        {
            foreach (var entry in ChangeTracker.Entries<AutomaticDiscountState>().ToList())
            {
                if (entry.State == EntityState.Deleted ||
                    ((entry.State == EntityState.Added || entry.State == EntityState.Modified) &&
                     (entry.Entity.IsDeleted || !entry.Entity.IsActive)))
                    throw new InvalidOperationException("حذف یا آرشیو وضعیت تخفیف خودکار مجاز نیست؛ وضعیت اجرا را تغییر دهید.");
            }
        }
    }
}
