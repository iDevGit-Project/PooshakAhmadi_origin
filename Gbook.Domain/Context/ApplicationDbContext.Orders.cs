using Gbook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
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
        // Order Management DbSets
        // ==========================================

        // Orders and OrderItems already exist
        // in ApplicationDbContext.cs.
        //
        // Do NOT declare them again.

        public DbSet<OrderStatusHistory> OrderStatusHistories
        { get; set; } = null!;


        // ==========================================
        // Order Management Configuration
        // ==========================================

        private static void ConfigureOrders(
            ModelBuilder builder)
        {
            // ======================================
            // Order Configuration
            // ======================================

            builder.Entity<Order>(entity =>
            {
                // ==================================
                // Table & Check Constraints
                // ==================================

                entity.ToTable("Orders", table =>
                {
                    // ----------------------------------
                    // Order Number
                    // ----------------------------------

                    table.HasCheckConstraint(
                        "CK_Orders_OrderNumber",

                        "LEN(LTRIM(RTRIM([OrderNumber]))) > 0"
                    );


                    // ----------------------------------
                    // Checkout Operation ID
                    // ----------------------------------

                    table.HasCheckConstraint(
                        "CK_Orders_CheckoutOperationId",

                        "[CheckoutOperationId] <> " +
                        "'00000000-0000-0000-0000-000000000000'"
                    );


                    // ----------------------------------
                    // Order Status
                    // ----------------------------------

                    table.HasCheckConstraint(
                        "CK_Orders_Status",

                        "[Status] IN (1,2,3,4,5,6,7,8,9)"
                    );


                    // ----------------------------------
                    // Payment Status
                    // ----------------------------------

                    table.HasCheckConstraint(
                        "CK_Orders_PaymentStatus",

                        "[PaymentStatus] IN (1,2,3,4,5,6,7,8)"
                    );


                    // ----------------------------------
                    // Sales Channel
                    // ----------------------------------

                    table.HasCheckConstraint(
                        "CK_Orders_SalesChannel",

                        "[SalesChannel] IN (1,2)"
                    );


                    // ----------------------------------
                    // Subtotal
                    // ----------------------------------

                    table.HasCheckConstraint(
                        "CK_Orders_SubtotalAmount",

                        "[SubtotalAmount] >= 0"
                    );


                    // ----------------------------------
                    // Discount
                    // ----------------------------------

                    table.HasCheckConstraint(
                        "CK_Orders_DiscountAmount",

                        "[DiscountAmount] >= 0 AND " +
                        "[DiscountAmount] <= [SubtotalAmount]"
                    );


                    // ----------------------------------
                    // Shipping Amount
                    // ----------------------------------

                    table.HasCheckConstraint(
                        "CK_Orders_ShippingAmount",

                        "[ShippingAmount] >= 0"
                    );


                    // ----------------------------------
                    // Total Amount
                    // ----------------------------------

                    table.HasCheckConstraint(
                        "CK_Orders_TotalAmount",

                        "[TotalAmount] >= 0 AND " +

                        "[TotalAmount] = " +
                        "[SubtotalAmount] - " +
                        "[DiscountAmount] + " +
                        "[ShippingAmount]"
                    );


                    // ----------------------------------
                    // Paid Status Consistency
                    // ----------------------------------

                    table.HasCheckConstraint(
                        "CK_Orders_PaidConsistency",

                        "([IsPaid] = 0 AND [PaidAt] IS NULL) OR " +
                        "([IsPaid] = 1 AND [PaidAt] IS NOT NULL)"
                    );


                    // ----------------------------------
                    // Recipient Information
                    // ----------------------------------

                    table.HasCheckConstraint(
                        "CK_Orders_Recipient",

                        "LEN(LTRIM(RTRIM([RecipientFullName]))) > 0 " +
                        "AND " +
                        "LEN(LTRIM(RTRIM([RecipientMobileNumber]))) > 0"
                    );


                    // ----------------------------------
                    // Shipping Address
                    // ----------------------------------

                    table.HasCheckConstraint(
                        "CK_Orders_ShippingAddress",

                        "LEN(LTRIM(RTRIM([ShippingProvince]))) > 0 " +
                        "AND " +
                        "LEN(LTRIM(RTRIM([ShippingCity]))) > 0 " +
                        "AND " +
                        "LEN(LTRIM(RTRIM([ShippingAddressLine]))) > 0"
                    );


                    // ----------------------------------
                    // Reservation Group
                    // ----------------------------------

                    table.HasCheckConstraint(
                        "CK_Orders_ReservationGroup",

                        "[ReservationGroupId] IS NULL OR " +
                        "[ReservationGroupId] <> " +
                        "'00000000-0000-0000-0000-000000000000'"
                    );


                    // ----------------------------------
                    // Shipping Dates
                    // ----------------------------------

                    table.HasCheckConstraint(
                        "CK_Orders_ShippingDates",

                        "[DeliveredAt] IS NULL OR " +
                        "([ShippedAt] IS NOT NULL AND " +
                        "[DeliveredAt] >= [ShippedAt])"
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
                // Identity User Relation
                // ==================================

                entity.HasOne(x => x.User)
                    .WithMany(x => x.Orders)
                    .HasForeignKey(x => x.UserId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Restrict);


                // ==================================
                // Shopping Cart Relation
                // ==================================

                entity.HasOne(x => x.CustomerShoppingCart)
                    .WithMany()
                    .HasForeignKey(x => x.CustomerShoppingCartId)
                    .OnDelete(DeleteBehavior.Restrict);


                // ==================================
                // Warehouse Relation
                // ==================================

                entity.HasOne(x => x.Warehouse)
                    .WithMany()
                    .HasForeignKey(x => x.WarehouseId)
                    .OnDelete(DeleteBehavior.Restrict);


                // ==================================
                // Unique Order Number
                // ==================================

                entity.HasIndex(x => x.OrderNumber)
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_Orders_OrderNumber");


                // ==================================
                // Checkout Idempotency
                // ==================================

                entity.HasIndex(x => x.CheckoutOperationId)
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_Orders_CheckoutOperationId");


                // ==================================
                // Reservation Group
                // ==================================

                entity.HasIndex(x => x.ReservationGroupId)
                    .IsUnique()
                    .HasFilter(
                        "[ReservationGroupId] IS NOT NULL")
                    .HasDatabaseName(
                        "UX_Orders_ReservationGroupId");


                // ==================================
                // Customer Order History
                // ==================================

                entity.HasIndex(x => new
                {
                    x.CustomerId,
                    x.OrderDate
                })
                .HasDatabaseName(
                    "IX_Orders_Customer_Date");


                // ==================================
                // User Order History
                // ==================================

                entity.HasIndex(x => new
                {
                    x.UserId,
                    x.OrderDate
                })
                .HasDatabaseName(
                    "IX_Orders_User_Date");


                // ==================================
                // Shopping Cart Lookup
                // ==================================

                entity.HasIndex(x => x.CustomerShoppingCartId)
                    .HasDatabaseName(
                        "IX_Orders_ShoppingCart");


                // ==================================
                // Order Management Index
                // ==================================

                entity.HasIndex(x => new
                {
                    x.Status,
                    x.OrderDate
                })
                .HasDatabaseName(
                    "IX_Orders_Status_Date");


                // ==================================
                // Payment Management Index
                // ==================================

                entity.HasIndex(x => new
                {
                    x.PaymentStatus,
                    x.OrderDate
                })
                .HasDatabaseName(
                    "IX_Orders_PaymentStatus_Date");


                // ==================================
                // Warehouse Order Index
                // ==================================

                entity.HasIndex(x => new
                {
                    x.WarehouseId,
                    x.Status
                })
                .HasDatabaseName(
                    "IX_Orders_Warehouse_Status");


                // ==================================
                // Financial Precision
                // ==================================

                entity.Property(x => x.SubtotalAmount)
                    .HasPrecision(18, 2);

                entity.Property(x => x.DiscountAmount)
                    .HasPrecision(18, 2);

                entity.Property(x => x.ShippingAmount)
                    .HasPrecision(18, 2);

                entity.Property(x => x.TotalAmount)
                    .HasPrecision(18, 2);


                // ==================================
                // Enum Configuration
                // ==================================

                entity.Property(x => x.Status)
                    .HasConversion<int>();

                entity.Property(x => x.PaymentStatus)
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
            // OrderItem Configuration
            // ======================================

            builder.Entity<OrderItem>(entity =>
            {
                // ==================================
                // Table & Check Constraints
                // ==================================

                entity.ToTable("OrderItems", table =>
                {
                    // ----------------------------------
                    // Quantity
                    // ----------------------------------

                    table.HasCheckConstraint(
                        "CK_OrderItems_Quantity",

                        "[Quantity] > 0 AND ([SaleMode] = 2 OR [Quantity] <= 100)"
                    );


                    // ----------------------------------
                    // Unit List Price
                    // ----------------------------------

                    table.HasCheckConstraint(
                        "CK_OrderItems_UnitListPrice",

                        "[UnitListPrice] >= 0"
                    );


                    // ----------------------------------
                    // Unit Discount
                    // ----------------------------------

                    table.HasCheckConstraint(
                        "CK_OrderItems_UnitDiscountAmount",

                        "[UnitDiscountAmount] >= 0 AND " +
                        "[UnitDiscountAmount] <= [UnitListPrice]"
                    );


                    // ----------------------------------
                    // Final Unit Price
                    // ----------------------------------

                    table.HasCheckConstraint(
                        "CK_OrderItems_Price",

                        "[Price] >= 0 AND " +
                        "[Price] = [UnitListPrice] - " +
                        "[UnitDiscountAmount]"
                    );


                    // ----------------------------------
                    // Line Subtotal
                    // ----------------------------------

                    table.HasCheckConstraint(
                        "CK_OrderItems_LineSubtotal",

                        "[LineSubtotal] = " +
                        "[UnitListPrice] * [Quantity]"
                    );


                    // ----------------------------------
                    // Line Discount
                    // ----------------------------------

                    table.HasCheckConstraint(
                        "CK_OrderItems_LineDiscountAmount",

                        "[LineDiscountAmount] = " +
                        "[UnitDiscountAmount] * [Quantity]"
                    );


                    // ----------------------------------
                    // Line Total
                    // ----------------------------------

                    table.HasCheckConstraint(
                        "CK_OrderItems_LineTotal",

                        "[LineTotal] = " +
                        "[Price] * [Quantity]"
                    );


                    // ----------------------------------
                    // Product Title Snapshot
                    // ----------------------------------

                    table.HasCheckConstraint(
                        "CK_OrderItems_ProductTitle",

                        "LEN(LTRIM(RTRIM([ProductTitle]))) > 0"
                    );
                });


                // ==================================
                // Primary Key
                // ==================================

                entity.HasKey(x => x.Id);


                // ==================================
                // Order Relation
                // ==================================

                entity.HasOne(x => x.Order)
                    .WithMany(x => x.OrderItems)
                    .HasForeignKey(x => x.OrderId)
                    .OnDelete(DeleteBehavior.Restrict);


                // ==================================
                // Product Relation
                // ==================================

                // This relationship is already
                // configured in the main DbContext.
                //
                // Do not redefine it here.


                // ==================================
                // Product Variant Relation
                // ==================================

                entity.HasOne(x => x.ProductVariant)
                    .WithMany()
                    .HasForeignKey(x => x.ProductVariantId)
                    .OnDelete(DeleteBehavior.Restrict);


                // ==================================
                // Warehouse Inventory Relation
                // ==================================

                entity.HasOne<WarehouseInventory>()
                    .WithMany()
                    .HasForeignKey(x => x.WarehouseInventoryId)
                    .OnDelete(DeleteBehavior.Restrict);


                // ==================================
                // Order Item Lookup
                // ==================================

                entity.HasIndex(x => x.OrderId)
                    .HasDatabaseName(
                        "IX_OrderItems_Order");


                // ==================================
                // Variant Lookup
                // ==================================

                entity.HasIndex(x => x.ProductVariantId)
                    .HasDatabaseName(
                        "IX_OrderItems_Variant");


                // ==================================
                // Inventory Source Lookup
                // ==================================

                entity.HasIndex(x => x.WarehouseInventoryId)
                    .HasDatabaseName(
                        "IX_OrderItems_WarehouseInventory");


                // ==================================
                // Financial Precision
                // ==================================

                entity.Property(x => x.UnitListPrice)
                    .HasPrecision(18, 2);

                entity.Property(x => x.UnitDiscountAmount)
                    .HasPrecision(18, 2);

                entity.Property(x => x.Price)
                    .HasPrecision(18, 2);

                entity.Property(x => x.LineSubtotal)
                    .HasPrecision(18, 2);

                entity.Property(x => x.LineDiscountAmount)
                    .HasPrecision(18, 2);

                entity.Property(x => x.LineTotal)
                    .HasPrecision(18, 2);


                // ==================================
                // Optimistic Concurrency
                // ==================================

                entity.Property(x => x.RowVersion)
                    .IsRowVersion();
            });


            // ======================================
            // OrderStatusHistory Configuration
            // ======================================

            builder.Entity<OrderStatusHistory>(entity =>
            {
                // ==================================
                // Table & Check Constraints
                // ==================================

                entity.ToTable(
                    "OrderStatusHistories",
                    table =>
                    {
                        // ----------------------------------
                        // Previous Status
                        // ----------------------------------

                        table.HasCheckConstraint(
                            "CK_OrderStatusHistories_PreviousStatus",

                            "[PreviousStatus] IS NULL OR " +
                            "[PreviousStatus] IN " +
                            "(1,2,3,4,5,6,7,8,9)"
                        );


                        // ----------------------------------
                        // New Status
                        // ----------------------------------

                        table.HasCheckConstraint(
                            "CK_OrderStatusHistories_NewStatus",

                            "[NewStatus] IN " +
                            "(1,2,3,4,5,6,7,8,9)"
                        );


                        // ----------------------------------
                        // Immutable Record Status
                        // ----------------------------------

                        table.HasCheckConstraint(
                            "CK_OrderStatusHistories_RecordStatus",

                            "[IsDeleted] = 0 AND " +
                            "[IsActive] = 1"
                        );
                    });


                // ==================================
                // Primary Key
                // ==================================

                entity.HasKey(x => x.Id);


                // ==================================
                // Order Relation
                // ==================================

                entity.HasOne(x => x.Order)
                    .WithMany(x => x.StatusHistories)
                    .HasForeignKey(x => x.OrderId)
                    .OnDelete(DeleteBehavior.Restrict);


                // ==================================
                // Order Status History Index
                // ==================================

                entity.HasIndex(x => new
                {
                    x.OrderId,
                    x.ChangedAt,
                    x.Id
                })
                .HasDatabaseName(
                    "IX_OrderStatusHistories_Order_Date");


                // ==================================
                // System Generated Index
                // ==================================

                entity.HasIndex(x => new
                {
                    x.IsSystemGenerated,
                    x.ChangedAt
                })
                .HasDatabaseName(
                    "IX_OrderStatusHistories_System_Date");


                // ==================================
                // Enum Configuration
                // ==================================

                entity.Property(x => x.PreviousStatus)
                    .HasConversion<int>();

                entity.Property(x => x.NewStatus)
                    .HasConversion<int>();


                // ==================================
                // Optimistic Concurrency
                // ==================================

                entity.Property(x => x.RowVersion)
                    .IsRowVersion();
            });
        }


        // ==========================================
        // Protect Order Status History
        // ==========================================

        private void ProtectOrderStatusHistory()
        {
            var entries = ChangeTracker
                .Entries<OrderStatusHistory>()
                .ToList();

            foreach (var entry in entries)
            {
                // ==================================
                // Prevent Modification & Deletion
                // ==================================

                if (entry.State == EntityState.Modified ||
                    entry.State == EntityState.Deleted)
                {
                    throw new InvalidOperationException(
                        "ویرایش، آرشیو یا حذف تاریخچه " +
                        "وضعیت سفارش مجاز نیست.");
                }


                // ==================================
                // Validate New History Records
                // ==================================

                if (entry.State == EntityState.Added)
                {
                    if (entry.Entity.IsDeleted ||
                        !entry.Entity.IsActive)
                    {
                        throw new InvalidOperationException(
                            "رکورد تاریخچه سفارش باید " +
                            "فعال و غیرآرشیوی باشد.");
                    }
                }
            }
        }
    }
}
