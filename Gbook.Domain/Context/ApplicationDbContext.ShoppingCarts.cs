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
        // Shopping Cart DbSets
        // ==========================================

        public DbSet<CustomerShoppingCart> CustomerShoppingCarts
        { get; set; } = null!;

        public DbSet<CustomerShoppingCartItem> CustomerShoppingCartItems
        { get; set; } = null!;


        // ==========================================
        // Shopping Cart Configuration
        // ==========================================

        private static void ConfigureShoppingCarts(ModelBuilder builder)
        {
            // ======================================
            // Customer Shopping Cart
            // ======================================

            builder.Entity<CustomerShoppingCart>(entity =>
            {
                entity.ToTable(
                    "CustomerShoppingCarts",
                    table =>
                    {
                        // ----------------------------------
                        // Cart Ownership
                        // ----------------------------------

                        table.HasCheckConstraint(
                            "CK_CustomerShoppingCarts_Owner",

                            "([CustomerId] IS NOT NULL " +
                            "AND [GuestTokenHash] IS NULL) OR " +

                            "([CustomerId] IS NULL " +
                            "AND [GuestTokenHash] IS NOT NULL " +
                            "AND LEN([GuestTokenHash]) = 64)"
                        );


                        // ----------------------------------
                        // Cart Status
                        // ----------------------------------

                        table.HasCheckConstraint(
                            "CK_CustomerShoppingCarts_Status",

                            "[Status] IN (1, 2, 3)"
                        );


                        // ----------------------------------
                        // Sales Channel
                        // ----------------------------------

                        table.HasCheckConstraint(
                            "CK_CustomerShoppingCarts_SalesChannel",

                            "[SalesChannel] IN (1, 2)"
                        );


                        // ----------------------------------
                        // Converted Cart
                        // ----------------------------------

                        table.HasCheckConstraint(
                            "CK_CustomerShoppingCarts_Converted",

                            "([Status] = 2 AND " +
                            "[ConvertedAt] IS NOT NULL) OR " +
                            "([Status] <> 2 AND " +
                            "[ConvertedAt] IS NULL)"
                        );


                        // ----------------------------------
                        // Abandoned Cart
                        // ----------------------------------

                        table.HasCheckConstraint(
                            "CK_CustomerShoppingCarts_Abandoned",

                            "([Status] = 3 AND " +
                            "[AbandonedAt] IS NOT NULL) OR " +
                            "([Status] <> 3 AND " +
                            "[AbandonedAt] IS NULL)"
                        );
                    });


                // ==================================
                // Primary Key
                // ==================================

                entity.HasKey(x => x.Id);


                // ==================================
                // Customer Relation
                // ==================================

                entity.HasOne(x => x.Customer)
                    .WithMany()
                    .HasForeignKey(x => x.CustomerId)
                    .OnDelete(DeleteBehavior.Restrict);


                // ==================================
                // Unique Active Customer Cart
                // ==================================

                entity.HasIndex(x => x.CustomerId)
                    .IsUnique()
                    .HasFilter(
                        "[CustomerId] IS NOT NULL " +
                        "AND [Status] = 1 " +
                        "AND [IsDeleted] = 0")
                    .HasDatabaseName(
                        "UX_CustomerShoppingCarts_ActiveCustomer");


                // ==================================
                // Unique Active Guest Cart
                // ==================================

                entity.HasIndex(x => x.GuestTokenHash)
                    .IsUnique()
                    .HasFilter(
                        "[GuestTokenHash] IS NOT NULL " +
                        "AND [Status] = 1 " +
                        "AND [IsDeleted] = 0")
                    .HasDatabaseName(
                        "UX_CustomerShoppingCarts_ActiveGuest");


                // ==================================
                // Activity Index
                // ==================================

                entity.HasIndex(x => new
                {
                    x.Status,
                    x.LastActivityAt
                });


                // ==================================
                // Enum Configuration
                // ==================================

                entity.Property(x => x.Status)
                    .HasConversion<int>();

                entity.Property(x => x.SalesChannel)
                    .HasConversion<int>();


                // ==================================
                // Optimistic Concurrency
                // ==================================

                entity.Property(x => x.RowVersion)
                    .IsRowVersion();
            });

            // ======================================
            // Customer Shopping Cart Item
            // ======================================

            builder.Entity<CustomerShoppingCartItem>(entity =>
            {
                entity.ToTable(
                    "CustomerShoppingCartItems",
                    table =>
                    {
                        // ----------------------------------
                        // Quantity Validation
                        // ----------------------------------

                        table.HasCheckConstraint(
                            "CK_CustomerShoppingCartItems_Quantity",

                            "[Quantity] > 0 AND ([SaleMode] = 2 OR [Quantity] <= 100)"
                        );
                        table.HasCheckConstraint("CK_CartItems_SaleSelection",
                            "([SaleMode] IN (1,3) AND [ProductVariantId] IS NOT NULL AND [SalePackId] IS NULL) OR " +
                            "([SaleMode] = 2 AND [ProductVariantId] IS NULL AND [SalePackId] IS NOT NULL)");
                    });


                // ==================================
                // Primary Key
                // ==================================

                entity.HasKey(x => x.Id);


                // ==================================
                // Cart Relation
                // ==================================

                entity.HasOne(x => x.CustomerShoppingCart)
                    .WithMany(x => x.Items)
                    .HasForeignKey(
                        x => x.CustomerShoppingCartId)
                    .OnDelete(DeleteBehavior.Restrict);


                // ==================================
                // Product Variant Relation
                // ==================================

                entity.HasOne(x => x.ProductVariant)
                    .WithMany()
                    .HasForeignKey(x => x.ProductVariantId)
                    .OnDelete(DeleteBehavior.Restrict);


                // ==================================
                // Unique Variant Per Cart
                // ==================================

                entity.HasIndex(x => new
                {
                    x.CustomerShoppingCartId,
                    x.ProductVariantId,
                    x.SaleMode
                })
                .IsUnique().HasFilter("[ProductVariantId] IS NOT NULL")
                .HasDatabaseName("UX_CustomerShoppingCartItems_Cart_Variant_Mode");

                entity.Property(x => x.SaleMode).HasDefaultValue(PooshakAhmadi.Domain.Enums.SaleMode.Retail).HasSentinel((PooshakAhmadi.Domain.Enums.SaleMode)0);
                entity.HasOne(x => x.SalePack).WithMany().HasForeignKey(x => x.SalePackId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(x => new { x.CustomerShoppingCartId, x.SalePackId })
                    .IsUnique().HasFilter("[SalePackId] IS NOT NULL");


                // ==================================
                // Query Optimization
                // ==================================

                entity.HasIndex(x => new
                {
                    x.CustomerShoppingCartId,
                    x.IsDeleted,
                    x.IsActive
                });


                // ==================================
                // Optimistic Concurrency
                // ==================================

                entity.Property(x => x.RowVersion)
                    .IsRowVersion();
            });
        }
    }
}
