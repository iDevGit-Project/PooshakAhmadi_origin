using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Domain.Context
{
    public partial class ApplicationDbContext
    {
        // ==========================================
        // Sales Channel Pricing DbSet
        // ==========================================

        public DbSet<SalesChannelPrice> SalesChannelPrices
        { get; set; } = null!;


        // ==========================================
        // Sales Channel Pricing Configuration
        // ==========================================

        private static void ConfigureSalesChannelPricing(
            ModelBuilder builder)
        {
            // ======================================
            // SalesChannelPrice
            // ======================================

            builder.Entity<SalesChannelPrice>(entity =>
            {
                // ==================================
                // Table & Check Constraints
                // ==================================

                entity.ToTable("SalesChannelPrices", table =>
                {
                    table.HasCheckConstraint(
                        "CK_SalesChannelPrices_Channel",
                        "[Channel] IN (1, 2)");

                    table.HasCheckConstraint(
                        "CK_SalesChannelPrices_Price",
                        "[Price] >= 0");

                    table.HasCheckConstraint(
                        "CK_SalesChannelPrices_Discount",
                        "[DiscountedPrice] IS NULL OR " +
                        "([DiscountedPrice] > 0 AND " +
                        "[DiscountedPrice] <= [Price])");

                    table.HasCheckConstraint(
                        "CK_SalesChannelPrices_CustomPrice",
                        "[UseCustomPrice] = 0 OR " +
                        "[Price] > 0");
                });


                // ==================================
                // Primary Key
                // ==================================

                entity.HasKey(x => x.Id);


                // ==================================
                // Product Variant Relation
                // ==================================

                entity.HasOne(x => x.ProductVariant)
                    .WithMany()
                    .HasForeignKey(x => x.ProductVariantId)
                    .OnDelete(DeleteBehavior.Restrict);


                // ==================================
                // User Relation
                // ==================================

                entity.HasOne(x => x.LastUpdatedByUser)
                    .WithMany()
                    .HasForeignKey(x => x.LastUpdatedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);


                // ==================================
                // Unique Channel Price
                // ==================================

                entity.HasIndex(x => new
                {
                    x.ProductVariantId,
                    x.Channel
                })
                .IsUnique()
                .HasDatabaseName(
                    "UX_SalesChannelPrices_Variant_Channel");


                // ==================================
                // Query Optimization
                // ==================================

                entity.HasIndex(x => new
                {
                    x.Channel,
                    x.IsActive,
                    x.IsDeleted,
                    x.UseCustomPrice
                });


                // ==================================
                // Decimal Precision
                // ==================================

                entity.Property(x => x.Price)
                    .HasPrecision(18, 2);

                entity.Property(x => x.DiscountedPrice)
                    .HasPrecision(18, 2);


                // ==================================
                // Enum Configuration
                // ==================================

                entity.Property(x => x.Channel)
                    .HasConversion<int>();


                // ==================================
                // Optimistic Concurrency
                // ==================================

                entity.Property(x => x.RowVersion)
                    .IsRowVersion();
            });


            // ======================================
            // ProductPriceHistory Extension
            // ======================================

            builder.Entity<ProductPriceHistory>(entity =>
            {
                // ==================================
                // Sales Channel Index
                // ==================================

                entity.HasIndex(x => new
                {
                    x.ProductVariantId,
                    x.Channel,
                    x.ChangedAt
                })
                .HasDatabaseName(
                    "IX_PriceHistories_SalesChannel");


                // ==================================
                // Sales Channel Check Constraints
                // ==================================

                entity.ToTable("ProductPriceHistories", table =>
                {
                    table.HasCheckConstraint(
                        "CK_PriceHistories_Channel",

                        "([PriceScope] IN (1, 2) " +
                        "AND [Channel] IS NULL) OR " +

                        "([PriceScope] = 3 " +
                        "AND [Channel] IS NOT NULL " +
                        "AND [Channel] IN (1, 2))");


                    table.HasCheckConstraint(
                        "CK_PriceHistories_ChannelEvent",

                        "([PriceScope] = 3 " +
                        "AND [ChangeType] IN (16,17,18)) OR " +

                        "([PriceScope] IN (1,2) " +
                        "AND [ChangeType] NOT IN (16,17,18))");
                });
            });
        }
    }
}
