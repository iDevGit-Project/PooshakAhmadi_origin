using Gbook.Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PooshakAhmadi.Domain.Entities;
using PooshakAhmadi.Domain.Enums;
using System.Linq.Expressions;


namespace Gbook.Domain.Context
{
    public partial class ApplicationDbContext: IdentityDbContext<ApplicationUser, ApplicationRole, int>
    {
        // =====================================
        // Constructor
        // =====================================

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options): base(options)
        {

        }

        // =====================================
        // Catalog
        // =====================================

        public DbSet<Category> Categories { get; set; }

        public DbSet<Brand> Brands { get; set; }

        public DbSet<Product> Products { get; set; }

        public DbSet<ProductVariant> ProductVariants { get; set; }

        public DbSet<ProductImage> ProductImages { get; set; }

        public DbSet<ProductFeature> ProductFeatures { get; set; }

        public DbSet<ProductReview> ProductReviews { get; set; }

        // =====================================
        // Dynamic Product Attributes
        // =====================================

        public DbSet<ProductAttribute> ProductAttributes { get; set; }

        public DbSet<ProductAttributeValue> ProductAttributeValues { get; set; }

        public DbSet<VariantAttributeValue> VariantAttributeValues { get; set; }

        public DbSet<ProductAttributeAssignment> ProductAttributeAssignments { get; set; }

        public DbSet<SpecialOffer> SpecialOffers { get; set; }

        // =====================================
        // Content
        // =====================================

        public DbSet<Slider> Sliders { get; set; }

        public DbSet<Banner> Banners { get; set; }

        public DbSet<BlogPost> BlogPosts { get; set; }

        // =====================================
        // Sales
        // =====================================

        public DbSet<Order> Orders { get; set; }

        public DbSet<OrderItem> OrderItems { get; set; }

        // =====================================
        // Authentication
        // =====================================

        public DbSet<RefreshToken> RefreshTokens { get; set; }

        public DbSet<OtpCode> OtpCodes { get; set; }

        // =====================================
        // Administration
        // =====================================

        public DbSet<DeveloperNote> DeveloperNotes { get; set; }

        public DbSet<SiteSetting> SiteSettings { get; set; }

        // =====================================
        // Warehouse Management
        // =====================================

        public DbSet<Warehouse> Warehouses { get; set; }

        public DbSet<WarehouseInventory> WarehouseInventories { get; set; }

        public DbSet<InventoryTransaction> InventoryTransactions { get; set; }
        public DbSet<InventoryReservation> InventoryReservations { get; set; }

        // =====================================
        // Hybrid Pricing Management
        // =====================================

        public DbSet<WarehouseProductPrice> WarehouseProductPrices{ get; set; }

        public DbSet<ProductPriceHistory> ProductPriceHistories{ get; set; }

        // =====================================
        // Model Configuration
        // =====================================

        protected override void OnModelCreating(
            ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // =====================================
            // ProductAuthor
            // =====================================

            builder.Entity<ProductAuthor>()
                .HasKey(pa => new
                {
                    pa.ProductId,
                    pa.AuthorId
                });

            // =====================================
            // Product - SpecialOffer
            // =====================================

            builder.Entity<Product>()
                .HasOne(p => p.SpecialOffer)
                .WithOne(s => s.Product)
                .HasForeignKey<SpecialOffer>(
                    s => s.ProductId
                );

            // =====================================
            // OrderItem - Product
            // =====================================

            builder.Entity<OrderItem>()
                .HasOne(oi => oi.Product)
                .WithMany()
                .HasForeignKey(oi => oi.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================================
            // ProductFeature - Product
            // =====================================

            builder.Entity<ProductFeature>()
                .HasOne(pf => pf.Product)
                .WithMany(p => p.ProductFeatures)
                .HasForeignKey(pf => pf.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================================
            // RefreshToken - ApplicationUser
            // =====================================

            /*
             * رابطه امنیتی موجود را حفظ می‌کنیم.
             *
             * سیاست نگهداری توکن‌ها در آینده
             * مستقل از داده‌های تجاری بررسی می‌شود.
             */

            builder.Entity<RefreshToken>()
                .HasOne(rt => rt.User)
                .WithMany(u => u.RefreshTokens)
                .HasForeignKey(rt => rt.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // =====================================
            // Decimal Precision
            // =====================================

            builder.Entity<Product>()
                .Property(p => p.Price)
                .HasColumnType("decimal(18,2)");

            builder.Entity<Product>()
                .Property(p => p.DiscountedPrice)
                .HasColumnType("decimal(18,2)");

            builder.Entity<SpecialOffer>()
                .Property(s => s.SpecialPrice)
                .HasColumnType("decimal(18,2)");

            builder.Entity<Order>()
                .Property(o => o.TotalAmount)
                .HasColumnType("decimal(18,2)");

            builder.Entity<OrderItem>()
                .Property(oi => oi.Price)
                .HasColumnType("decimal(18,2)");

            // =====================================
            // OTP
            // =====================================

            builder.ApplyConfiguration(
                new OtpCodeConfiguration()
            );

            // =====================================
            // Product - ProductVariant
            // =====================================

            builder.Entity<ProductVariant>()
                .HasOne(v => v.Product)
                .WithMany(p => p.ProductVariants)
                .HasForeignKey(v => v.ProductId)
                .OnDelete(DeleteBehavior.Restrict);


            // =====================================
            // ProductVariant - Unique SKU
            // =====================================

            builder.Entity<ProductVariant>()
                .HasIndex(v => v.SKU)
                .IsUnique();


            // =====================================
            // ProductVariant - Decimal Precision
            // =====================================

            builder.Entity<ProductVariant>()
                .Property(v => v.Price)
                .HasColumnType("decimal(18,2)");

            builder.Entity<ProductVariant>()
                .Property(v => v.DiscountedPrice)
                .HasColumnType("decimal(18,2)");


            // =====================================
            // ProductVariant - Product Index
            // =====================================

            builder.Entity<ProductVariant>()
                .HasIndex(v => new
                {
                    v.ProductId,
                    v.IsDeleted,
                    v.IsActive
                });

            // =====================================
            // Product - ProductImage
            // =====================================

            builder.Entity<ProductImage>()
                .HasOne(i => i.Product)
                .WithMany(p => p.ProductImages)
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.Restrict);


            // =====================================
            // Product - ProductReview
            // =====================================

            builder.Entity<ProductReview>()
                .HasOne(r => r.Product)
                .WithMany(p => p.ProductReviews)
                .HasForeignKey(r => r.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================================
            // Dynamic Product Attributes
            // =====================================

            ConfigureProductAttributes(builder);

            // ==========================================
            // Multi-Warehouse Inventory Management
            // ==========================================

            ConfigureWarehouses(builder);

            ConfigureWarehouseInventories(builder);

            ConfigureInventoryTransactions(builder);

            ConfigureInventoryReservations(builder);


            // ==========================================
            // Smart Pricing Architecture v3.0
            // ==========================================

            ConfigureHybridPricing(builder);

            ConfigureAutomaticDiscounts(builder);

            ConfigureSalesChannelPricing(builder);


            // ==========================================
            // Customer Management
            // ==========================================

            ConfigureCustomers(builder);

            // ==========================================
            // Shopping Cart Management
            // ==========================================

            ConfigureShoppingCarts(builder);

            // ==========================================
            // Order Management
            // ==========================================

            ConfigureOrders(builder);
            ConfigureSaleModes(builder);
            ConfigureFestivalPeriods(builder);
            ConfigureShipping(builder);
            ConfigureOrderReturns(builder);
            ConfigurePayments(builder);

            // ==========================================
            // Global Query Filter Configurations
            // ==========================================

            ConfigureGlobalQueryFilters(builder);

            ConfigureRowVersions(builder);
        }

        // ==========================================
        // Warehouse Management Configuration
        // ==========================================

        private static void ConfigureWarehouses(
            ModelBuilder builder)
        {
            builder.Entity<Warehouse>(entity =>
            {
                // ======================================
                // Table & Check Constraints
                // ======================================

                entity.ToTable("Warehouses", table =>
                {
                    table.HasCheckConstraint(
                        "CK_Warehouses_Capacity",
                        "[Capacity] IS NULL OR [Capacity] >= 0");

                    table.HasCheckConstraint(
                        "CK_Warehouses_Latitude",
                        "[Latitude] IS NULL OR " +
                        "[Latitude] BETWEEN -90 AND 90");

                    table.HasCheckConstraint(
                        "CK_Warehouses_Longitude",
                        "[Longitude] IS NULL OR " +
                        "[Longitude] BETWEEN -180 AND 180");

                    table.HasCheckConstraint(
                        "CK_Warehouses_FulfillmentPriority",
                        "[FulfillmentPriority] >= 1");

                    table.HasCheckConstraint(
                        "CK_Warehouses_DisplayOrder",
                        "[DisplayOrder] >= 0");

                    table.HasCheckConstraint(
                        "CK_Warehouses_DefaultStatus",
                        "[IsDefault] = 0 OR " +
                        "([IsActive] = 1 AND [IsDeleted] = 0)");

                    table.HasCheckConstraint(
                        "CK_Warehouses_OperatingDates",
                        "[ClosingDate] IS NULL OR " +
                        "[OpeningDate] IS NULL OR " +
                        "[ClosingDate] >= [OpeningDate]");
                });


                // ======================================
                // Primary Key
                // ======================================

                entity.HasKey(w => w.Id);


                // ======================================
                // Unique Warehouse Code
                // ======================================

                entity.HasIndex(w => w.Code)
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_Warehouses_Code");


                // ======================================
                // Only One Default Warehouse
                // ======================================

                entity.HasIndex(w => w.IsDefault)
                    .IsUnique()
                    .HasFilter(
                        "[IsDefault] = 1")
                    .HasDatabaseName(
                        "UX_Warehouses_Default");


                // ======================================
                // Fulfillment Index
                // ======================================

                entity.HasIndex(w => new
                {
                    w.IsDeleted,
                    w.IsActive,
                    w.AllowOnlineSales,
                    w.OperationalStatus,
                    w.FulfillmentPriority
                })
                .HasDatabaseName(
                    "IX_Warehouses_OnlineFulfillment");


                // ======================================
                // Location Index
                // ======================================

                entity.HasIndex(w => new
                {
                    w.Province,
                    w.City
                })
                .HasDatabaseName(
                    "IX_Warehouses_Location");


                // ======================================
                // Enum Configuration
                // ======================================

                entity.Property(w => w.WarehouseType)
                    .HasConversion<int>();

                entity.Property(w => w.OperationalStatus)
                    .HasConversion<int>();

                entity.Property(w => w.CapacityUnit)
                    .HasConversion<int>();


                // ======================================
                // Decimal Configuration
                // ======================================

                entity.Property(w => w.Capacity)
                    .HasPrecision(18, 2);

                entity.Property(w => w.Latitude)
                    .HasPrecision(9, 6);

                entity.Property(w => w.Longitude)
                    .HasPrecision(9, 6);


                // ======================================
                // Concurrency
                // ======================================

                entity.Property(w => w.RowVersion)
                    .IsRowVersion();
            });
        }

        // ==========================================
        // Append-Only Inventory Ledger Protection
        // ==========================================

        private void ProtectInventoryLedger()
        {
            var entries = ChangeTracker
                .Entries<InventoryTransaction>()
                .ToList();

            foreach (var entry in entries)
            {
                if (entry.State == EntityState.Modified ||
                    entry.State == EntityState.Deleted)
                {
                    throw new InvalidOperationException(
                        "ویرایش، آرشیو یا حذف اسناد گردش انبار مجاز نیست. " +
                        "برای اصلاح اطلاعات باید سند جبرانی ثبت شود.");
                }

                if (entry.State == EntityState.Added)
                {
                    if (!entry.Entity.IsActive ||
                        entry.Entity.IsDeleted)
                    {
                        throw new InvalidOperationException(
                            "سند گردش انبار باید فعال و غیرآرشیوی باشد.");
                    }
                }
            }
        }

        // ==========================================
        // Warehouse Inventory Configuration
        // ==========================================

        private static void ConfigureWarehouseInventories(
            ModelBuilder builder)
        {
            builder.Entity<WarehouseInventory>(entity =>
            {
                // ======================================
                // Table & Check Constraints
                // ======================================

                entity.ToTable("WarehouseInventories", table =>
                {
                    table.HasCheckConstraint(
                        "CK_WarehouseInventories_Stock",
                        "[Stock] >= 0");

                    table.HasCheckConstraint(
                        "CK_WarehouseInventories_ReservedStock",
                        "[ReservedStock] >= 0");

                    table.HasCheckConstraint(
                        "CK_WarehouseInventories_AvailableStock",
                        "[ReservedStock] <= [Stock]");

                    table.HasCheckConstraint(
                        "CK_WarehouseInventories_MinimumStock",
                        "[MinimumStock] >= 0");

                    table.HasCheckConstraint(
                        "CK_WarehouseInventories_MaximumStock",
                        "[MaximumStock] IS NULL OR " +
                        "[MaximumStock] >= [MinimumStock]");

                    table.HasCheckConstraint(
                        "CK_WarehouseInventories_ReorderPoint",
                        "[ReorderPoint] >= 0");

                    table.HasCheckConstraint(
                        "CK_WarehouseInventories_ReorderQuantity",
                        "[ReorderQuantity] >= 0");

                    table.HasCheckConstraint(
                        "CK_WarehouseInventories_LowStockThreshold",
                        "[LowStockThreshold] >= 0");

                    table.HasCheckConstraint(
                        "CK_WarehouseInventories_AverageCostPrice",
                        "[AverageCostPrice] IS NULL OR " +
                        "[AverageCostPrice] >= 0");

                    table.HasCheckConstraint(
                        "CK_WarehouseInventories_LastPurchasePrice",
                        "[LastPurchasePrice] IS NULL OR " +
                        "[LastPurchasePrice] >= 0");
                });


                // ======================================
                // Primary Key
                // ======================================

                entity.HasKey(i => i.Id);


                // ======================================
                // Warehouse Relation
                // ======================================

                entity.HasOne(i => i.Warehouse)
                    .WithMany(w => w.WarehouseInventories)
                    .HasForeignKey(i => i.WarehouseId)
                    .OnDelete(DeleteBehavior.Restrict);


                // ======================================
                // Product Variant Relation
                // ======================================

                entity.HasOne(i => i.ProductVariant)
                    .WithMany(v => v.WarehouseInventories)
                    .HasForeignKey(i => i.ProductVariantId)
                    .OnDelete(DeleteBehavior.Restrict);


                // ======================================
                // Unique Warehouse Inventory
                // ======================================

                entity.HasIndex(i => new
                {
                    i.WarehouseId,
                    i.ProductVariantId
                })
                .IsUnique()
                .HasDatabaseName(
                    "UX_WarehouseInventories_Warehouse_Variant");


                // ======================================
                // Product Variant Inventory Index
                // ======================================

                entity.HasIndex(i => new
                {
                    i.ProductVariantId,
                    i.IsDeleted,
                    i.IsActive
                })
                .HasDatabaseName(
                    "IX_WarehouseInventories_ProductVariant");


                // ======================================
                // Online Sales Index
                // ======================================

                entity.HasIndex(i => new
                {
                    i.WarehouseId,
                    i.IsDeleted,
                    i.IsActive,
                    i.AllowOnlineSales
                })
                .HasDatabaseName(
                    "IX_WarehouseInventories_OnlineSales");


                // ======================================
                // Storage Location Index
                // ======================================

                entity.HasIndex(i => new
                {
                    i.WarehouseId,
                    i.ZoneCode,
                    i.RackCode
                })
                .HasDatabaseName(
                    "IX_WarehouseInventories_StorageLocation");


                // ======================================
                // Decimal Precision
                // ======================================

                entity.Property(i => i.AverageCostPrice)
                    .HasPrecision(18, 2);

                entity.Property(i => i.LastPurchasePrice)
                    .HasPrecision(18, 2);


                // ======================================
                // Optimistic Concurrency
                // ======================================

                entity.Property(i => i.RowVersion)
                    .IsRowVersion();
            });
        }

        // ==========================================
        // Inventory Transaction Configuration
        // ==========================================

        private static void ConfigureInventoryTransactions(
            ModelBuilder builder)
        {
            builder.Entity<InventoryTransaction>(entity =>
            {
                // ======================================
                // Table & Check Constraints
                // ======================================

                entity.ToTable("InventoryTransactions", table =>
                {
                    table.HasCheckConstraint(
                        "CK_InventoryTransactions_StockBefore",
                        "[StockBefore] >= 0");

                    table.HasCheckConstraint(
                        "CK_InventoryTransactions_StockAfter",
                        "[StockAfter] >= 0");

                    table.HasCheckConstraint(
                        "CK_InventoryTransactions_ReservedBefore",
                        "[ReservedStockBefore] >= 0");

                    table.HasCheckConstraint(
                        "CK_InventoryTransactions_ReservedAfter",
                        "[ReservedStockAfter] >= 0");

                    table.HasCheckConstraint(
                        "CK_InventoryTransactions_StockBalance",
                        "[StockAfter] = " +
                        "CAST([StockBefore] AS BIGINT) + [StockChange]");

                    table.HasCheckConstraint(
                        "CK_InventoryTransactions_ReservedBalance",
                        "[ReservedStockAfter] = " +
                        "CAST([ReservedStockBefore] AS BIGINT) + " +
                        "[ReservedStockChange]");

                    table.HasCheckConstraint(
                        "CK_InventoryTransactions_ReservationBefore",
                        "[ReservedStockBefore] <= [StockBefore]");

                    table.HasCheckConstraint(
                        "CK_InventoryTransactions_ReservationAfter",
                        "[ReservedStockAfter] <= [StockAfter]");

                    table.HasCheckConstraint(
                        "CK_InventoryTransactions_NonZeroChange",
                        "[StockChange] <> 0 OR [ReservedStockChange] <> 0");

                    table.HasCheckConstraint(
                        "CK_InventoryTransactions_UnitCost",
                        "[UnitCost] IS NULL OR [UnitCost] >= 0");

                    table.HasCheckConstraint(
                        "CK_InventoryTransactions_AverageCostBefore",
                        "[AverageCostBefore] IS NULL OR " +
                        "[AverageCostBefore] >= 0");

                    table.HasCheckConstraint(
                        "CK_InventoryTransactions_AverageCostAfter",
                        "[AverageCostAfter] IS NULL OR " +
                        "[AverageCostAfter] >= 0");

                    table.HasCheckConstraint(
                        "CK_InventoryTransactions_ImmutableStatus",
                        "[IsDeleted] = 0 AND [IsActive] = 1");

                    table.HasCheckConstraint(
                        "CK_InventoryTransactions_SelfReversal",
                        "[ReversedTransactionId] IS NULL OR " +
                        "[ReversedTransactionId] <> [Id]");
                });


                // ======================================
                // Primary Key
                // ======================================

                entity.HasKey(t => t.Id);


                // ======================================
                // Warehouse Inventory Relation
                // ======================================

                entity.HasOne(t => t.WarehouseInventory)
                    .WithMany(i => i.InventoryTransactions)
                    .HasForeignKey(t => t.WarehouseInventoryId)
                    .OnDelete(DeleteBehavior.Restrict);


                // ======================================
                // User Relation
                // ======================================

                entity.HasOne(t => t.PerformedByUser)
                    .WithMany()
                    .HasForeignKey(t => t.PerformedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);


                // ======================================
                // Reversal Relation
                // ======================================

                entity.HasOne(t => t.ReversedTransaction)
                    .WithMany()
                    .HasForeignKey(t => t.ReversedTransactionId)
                    .OnDelete(DeleteBehavior.Restrict);


                // ======================================
                // Unique Transaction Number
                // ======================================

                entity.HasIndex(t => t.TransactionNumber)
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_InventoryTransactions_Number");


                // ======================================
                // Idempotency
                // ======================================

                entity.HasIndex(t => t.IdempotencyKey)
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_InventoryTransactions_IdempotencyKey");


                // ======================================
                // Group Operations
                // ======================================

                entity.HasIndex(t => t.OperationGroupId)
                    .HasDatabaseName(
                        "IX_InventoryTransactions_OperationGroup");


                // ======================================
                // Inventory History
                // ======================================

                entity.HasIndex(t => new
                {
                    t.WarehouseInventoryId,
                    t.TransactionDate,
                    t.Id
                })
                .HasDatabaseName(
                    "IX_InventoryTransactions_InventoryHistory");


                // ======================================
                // Reference Index
                // ======================================

                entity.HasIndex(t => new
                {
                    t.ReferenceType,
                    t.ReferenceId
                })
                .HasDatabaseName(
                    "IX_InventoryTransactions_Reference");


                // ======================================
                // Transaction Type Index
                // ======================================

                entity.HasIndex(t => new
                {
                    t.TransactionType,
                    t.TransactionDate
                })
                .HasDatabaseName(
                    "IX_InventoryTransactions_Type_Date");


                // ======================================
                // Enum Configuration
                // ======================================

                entity.Property(t => t.TransactionType)
                    .HasConversion<int>();

                entity.Property(t => t.ReferenceType)
                    .HasConversion<int>();


                // ======================================
                // Decimal Precision
                // ======================================

                entity.Property(t => t.UnitCost)
                    .HasPrecision(18, 2);

                entity.Property(t => t.AverageCostBefore)
                    .HasPrecision(18, 2);

                entity.Property(t => t.AverageCostAfter)
                    .HasPrecision(18, 2);


                // ======================================
                // Concurrency
                // ======================================

                entity.Property(t => t.RowVersion)
                    .IsRowVersion();
            });
        }

        // ==========================================
        // Inventory Reservation Configuration
        // ==========================================

        private static void ConfigureInventoryReservations(
            ModelBuilder builder)
        {
            builder.Entity<InventoryReservation>(entity =>
            {
                // ======================================
                // Table & Check Constraints
                // ======================================

                entity.ToTable("InventoryReservations", table =>
                {
                    table.HasCheckConstraint(
                        "CK_InventoryReservations_Quantity",
                        "[Quantity] > 0");

                    table.HasCheckConstraint(
                        "CK_InventoryReservations_Expiration",
                        "[ExpiresAt] > [ReservedAt]");

                    table.HasCheckConstraint(
                        "CK_InventoryReservations_Status",
                        "[Status] IN (1, 2, 3, 4, 5)");

                    table.HasCheckConstraint(
                        "CK_InventoryReservations_RecordStatus",
                        "[IsDeleted] = 0 AND [IsActive] = 1");

                    table.HasCheckConstraint(
                        "CK_InventoryReservations_ExtendedAt",
                        "[LastExtendedAt] IS NULL OR " +
                        "([LastExtendedAt] >= [ReservedAt] AND " +
                        "[LastExtendedAt] < [ExpiresAt])");

                    table.HasCheckConstraint(
                        "CK_InventoryReservations_CompletionStatus",

                        "(" +

                        // Active
                        "([Status] = 1 AND " +
                        "[CommittedAt] IS NULL AND " +
                        "[ReleasedAt] IS NULL AND " +
                        "[ExpiredAt] IS NULL AND " +
                        "[CancelledAt] IS NULL)" +

                        " OR " +

                        // Committed
                        "([Status] = 2 AND " +
                        "[CommittedAt] IS NOT NULL AND " +
                        "[CommittedAt] >= [ReservedAt] AND " +
                        "[CommittedAt] < [ExpiresAt] AND " +
                        "[ReleasedAt] IS NULL AND " +
                        "[ExpiredAt] IS NULL AND " +
                        "[CancelledAt] IS NULL)" +

                        " OR " +

                        // Released
                        "([Status] = 3 AND " +
                        "[ReleasedAt] IS NOT NULL AND " +
                        "[ReleasedAt] >= [ReservedAt] AND " +
                        "[CommittedAt] IS NULL AND " +
                        "[ExpiredAt] IS NULL AND " +
                        "[CancelledAt] IS NULL)" +

                        " OR " +

                        // Expired
                        "([Status] = 4 AND " +
                        "[ExpiredAt] IS NOT NULL AND " +
                        "[ExpiredAt] >= [ExpiresAt] AND " +
                        "[CommittedAt] IS NULL AND " +
                        "[ReleasedAt] IS NULL AND " +
                        "[CancelledAt] IS NULL)" +

                        " OR " +

                        // Cancelled
                        "([Status] = 5 AND " +
                        "[CancelledAt] IS NOT NULL AND " +
                        "[CancelledAt] >= [ReservedAt] AND " +
                        "[CommittedAt] IS NULL AND " +
                        "[ReleasedAt] IS NULL AND " +
                        "[ExpiredAt] IS NULL)" +

                        ")");
                });


                // ======================================
                // Primary Key
                // ======================================

                entity.HasKey(r => r.Id);


                // ======================================
                // Warehouse Inventory Relation
                // ======================================

                entity.HasOne(r => r.WarehouseInventory)
                    .WithMany(i => i.InventoryReservations)
                    .HasForeignKey(r => r.WarehouseInventoryId)
                    .OnDelete(DeleteBehavior.Restrict);


                // ======================================
                // User Relation
                // ======================================

                entity.HasOne(r => r.ReservedByUser)
                    .WithMany()
                    .HasForeignKey(r => r.ReservedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);


                // ======================================
                // Unique Reservation Number
                // ======================================

                entity.HasIndex(r => r.ReservationNumber)
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_InventoryReservations_Number");


                // ======================================
                // Idempotency Index
                // ======================================

                entity.HasIndex(r => r.IdempotencyKey)
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_InventoryReservations_IdempotencyKey");


                // ======================================
                // Expired Reservations Index
                // ======================================

                entity.HasIndex(r => r.ExpiresAt)
                    .HasFilter("[Status] = 1")
                    .HasDatabaseName(
                        "IX_InventoryReservations_Expiration");


                // ======================================
                // Reservation Group Index
                // ======================================

                entity.HasIndex(r => r.ReservationGroupId)
                    .HasDatabaseName(
                        "IX_InventoryReservations_Group");


                // ======================================
                // Inventory Reservation Index
                // ======================================

                entity.HasIndex(r => new
                {
                    r.WarehouseInventoryId,
                    r.Status
                })
                .HasDatabaseName(
                    "IX_InventoryReservations_InventoryStatus");


                // ======================================
                // Reference Index
                // ======================================

                entity.HasIndex(r => new
                {
                    r.ReferenceType,
                    r.ReferenceId
                })
                .HasDatabaseName(
                    "IX_InventoryReservations_Reference");


                // ======================================
                // Enum Configuration
                // ======================================

                entity.Property(r => r.Status)
                    .HasConversion<int>();

                entity.Property(r => r.ReferenceType)
                    .HasConversion<int>();


                // ======================================
                // Optimistic Concurrency
                // ======================================

                entity.Property(r => r.RowVersion)
                    .IsRowVersion();
            });
        }

        // ==========================================
        // Hybrid Pricing Configuration
        // ==========================================

        private static void ConfigureHybridPricing(
            ModelBuilder builder)
        {
            // ======================================
            // WarehouseProductPrice
            // ======================================

            builder.Entity<WarehouseProductPrice>(entity =>
            {
                entity.ToTable("WarehouseProductPrices", table =>
                {
                    table.HasCheckConstraint(
                        "CK_WarehouseProductPrices_Price",
                        "[Price] >= 0");

                    table.HasCheckConstraint(
                        "CK_WarehouseProductPrices_DiscountedPrice",
                        "[DiscountedPrice] IS NULL OR " +
                        "([DiscountedPrice] >= 0 AND " +
                        "[DiscountedPrice] <= [Price])");

                    table.HasCheckConstraint(
                        "CK_WarehouseProductPrices_CustomPrice",
                        "[UseCustomPrice] = 0 OR " +
                        "[Price] > 0");
                });


                // Primary Key
                entity.HasKey(p => p.Id);


                // Warehouse Inventory Relation
                entity.HasOne(p => p.WarehouseInventory)
                    .WithOne(i => i.WarehouseProductPrice)
                    .HasForeignKey<WarehouseProductPrice>(
                        p => p.WarehouseInventoryId)
                    .OnDelete(DeleteBehavior.Restrict);


                // User Relation
                entity.HasOne(p => p.LastUpdatedByUser)
                    .WithMany()
                    .HasForeignKey(p => p.LastUpdatedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);


                // Unique Warehouse Inventory Price
                entity.HasIndex(p => p.WarehouseInventoryId)
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_WarehouseProductPrices_Inventory");


                // Decimal Precision
                entity.Property(p => p.Price)
                    .HasPrecision(18, 2);

                entity.Property(p => p.DiscountedPrice)
                    .HasPrecision(18, 2);


                // Concurrency
                entity.Property(p => p.RowVersion)
                    .IsRowVersion();
            });


            // ======================================
            // ProductPriceHistory
            // ======================================

            builder.Entity<ProductPriceHistory>(entity =>
            {
                entity.ToTable("ProductPriceHistories", table =>
                {
                    table.HasCheckConstraint(
                        "CK_ProductPriceHistories_OldPrice",
                        "[OldPrice] IS NULL OR [OldPrice] >= 0");

                    table.HasCheckConstraint(
                        "CK_ProductPriceHistories_NewPrice",
                        "[NewPrice] >= 0");

                    table.HasCheckConstraint(
                        "CK_ProductPriceHistories_OldDiscountedPrice",
                        "[OldDiscountedPrice] IS NULL OR " +
                        "([OldPrice] IS NOT NULL AND " +
                        "[OldDiscountedPrice] >= 0 AND " +
                        "[OldDiscountedPrice] <= [OldPrice])");

                    table.HasCheckConstraint(
                        "CK_ProductPriceHistories_NewDiscountedPrice",
                        "[NewDiscountedPrice] IS NULL OR " +
                        "([NewDiscountedPrice] >= 0 AND " +
                        "[NewDiscountedPrice] <= [NewPrice])");

                    table.HasCheckConstraint(
                        "CK_ProductPriceHistories_PriceScope",

                        "([PriceScope] = 1 AND " +
                        "[WarehouseInventoryId] IS NULL) OR " +

                        "([PriceScope] = 2 AND " +
                        "[WarehouseInventoryId] IS NOT NULL) OR " +

                        "([PriceScope] = 3 AND " +
                        "[WarehouseInventoryId] IS NULL)");

                    table.HasCheckConstraint(
                        "CK_ProductPriceHistories_CustomPriceScope",

                        "([PriceScope] = 1 AND " +
                        "[OldUseCustomPrice] IS NULL AND " +
                        "[NewUseCustomPrice] IS NULL) OR " +

                        "([PriceScope] IN (2, 3) AND " +
                        "[NewUseCustomPrice] IS NOT NULL)");

                    table.HasCheckConstraint(
                        "CK_ProductPriceHistories_ChangeType",

                        "[ChangeType] IN (" +
                        "1,2,3,4,5,6,7,8,9,10," +
                        "11,12,13,14,15,16,17,18,99)");

                    table.HasCheckConstraint(
                        "CK_ProductPriceHistories_IdempotencyKey",
                        "LEN(LTRIM(RTRIM([IdempotencyKey]))) > 0");

                    table.HasCheckConstraint(
                        "CK_ProductPriceHistories_CustomPriceAmount",
                        "([OldUseCustomPrice] IS NULL OR " +
                        "[OldUseCustomPrice] = 0 OR " +
                        "([OldPrice] IS NOT NULL AND [OldPrice] > 0)) AND " +
                        "([NewUseCustomPrice] IS NULL OR " +
                        "[NewUseCustomPrice] = 0 OR [NewPrice] > 0)");

                    table.HasCheckConstraint(
                        "CK_ProductPriceHistories_RecordStatus",
                        "[IsDeleted] = 0 AND [IsActive] = 1");
                });


                // Primary Key
                entity.HasKey(h => h.Id);


                // Product Variant Relation
                entity.HasOne(h => h.ProductVariant)
                    .WithMany(v => v.ProductPriceHistories)
                    .HasForeignKey(h => h.ProductVariantId)
                    .OnDelete(DeleteBehavior.Restrict);


                // Composite FK: inventory must belong to the same variant.
                // Global history has a null WarehouseInventoryId.
                entity.HasOne(h => h.WarehouseInventory)
                    .WithMany(i => i.ProductPriceHistories)
                    .HasForeignKey(h => new
                    {
                        h.WarehouseInventoryId,
                        h.ProductVariantId
                    })
                    .HasPrincipalKey(i => new
                    {
                        i.Id,
                        i.ProductVariantId
                    })
                    .OnDelete(DeleteBehavior.Restrict);


                // User Relation
                entity.HasOne(h => h.ChangedByUser)
                    .WithMany()
                    .HasForeignKey(h => h.ChangedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);


                // Idempotency
                entity.HasIndex(h => h.IdempotencyKey)
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_ProductPriceHistories_IdempotencyKey");


                // Bulk Price Operations
                entity.HasIndex(h => h.OperationGroupId)
                    .HasDatabaseName(
                        "IX_ProductPriceHistories_OperationGroup");


                // Product Price History
                entity.HasIndex(h => new
                {
                    h.ProductVariantId,
                    h.ChangedAt,
                    h.Id
                })
                .HasDatabaseName(
                    "IX_ProductPriceHistories_Variant_Date");


                // Warehouse Price History
                entity.HasIndex(h => new
                {
                    h.WarehouseInventoryId,
                    h.ChangedAt
                })
                .HasDatabaseName(
                    "IX_ProductPriceHistories_Warehouse_Date");


                // Enum Configuration
                entity.Property(h => h.PriceScope)
                    .HasConversion<int>();

                entity.Property(h => h.ChangeType)
                    .HasConversion<int>();


                // Decimal Precision
                entity.Property(h => h.OldPrice)
                    .HasPrecision(18, 2);

                entity.Property(h => h.NewPrice)
                    .HasPrecision(18, 2);

                entity.Property(h => h.OldDiscountedPrice)
                    .HasPrecision(18, 2);

                entity.Property(h => h.NewDiscountedPrice)
                    .HasPrecision(18, 2);

                entity.Property(h => h.AppliedPercentage)
                    .HasPrecision(9, 2);

                entity.Property(h => h.AppliedAmount)
                    .HasPrecision(18, 2);


                // Concurrency
                entity.Property(h => h.RowVersion)
                    .IsRowVersion();
            });

            // ======================================
            // Global Product Variant Pricing
            // ======================================

            builder.Entity<ProductVariant>()
                .ToTable("ProductVariants", table =>
                {
                    table.HasCheckConstraint(
                        "CK_ProductVariants_Price",
                        "[Price] >= 0");

                    table.HasCheckConstraint(
                        "CK_ProductVariants_DiscountedPrice",
                        "[DiscountedPrice] IS NULL OR " +
                        "([DiscountedPrice] >= 0 AND " +
                        "[DiscountedPrice] <= [Price])");
                });
        }

        // ==========================================
        // Inventory Reservation Protection
        // ==========================================

        private void ProtectInventoryReservations()
        {
            var entries = ChangeTracker
                .Entries<InventoryReservation>()
                .ToList();

            foreach (var entry in entries)
            {
                if (entry.State == EntityState.Deleted)
                {
                    throw new InvalidOperationException(
                        "حذف سوابق رزرو موجودی مجاز نیست.");
                }

                if (entry.State == EntityState.Added ||
                    entry.State == EntityState.Modified)
                {
                    if (entry.Entity.IsDeleted ||
                        !entry.Entity.IsActive)
                    {
                        throw new InvalidOperationException(
                            "آرشیو یا غیرفعال‌سازی رکورد رزرو مجاز نیست. " +
                            "برای خاتمه رزرو، وضعیت آن را تغییر دهید.");
                    }
                }

                if (entry.State == EntityState.Added)
                {
                    if (entry.Entity.Status !=
                        InventoryReservationStatus.Active)
                    {
                        throw new InvalidOperationException(
                            "رزرو جدید باید دارای وضعیت فعال باشد.");
                    }
                }
            }
        }

        // ==========================================
        // Append-Only Price History Protection
        // ==========================================

        private void ProtectProductPriceHistory()
        {
            var entries = ChangeTracker
                .Entries<ProductPriceHistory>()
                .ToList();

            foreach (var entry in entries)
            {
                if (entry.State == EntityState.Modified ||
                    entry.State == EntityState.Deleted)
                {
                    throw new InvalidOperationException(
                        "ویرایش، آرشیو یا حذف تاریخچه تغییرات قیمت مجاز نیست.");
                }

                if (entry.State == EntityState.Added)
                {
                    if (entry.Entity.IsDeleted ||
                        !entry.Entity.IsActive)
                    {
                        throw new InvalidOperationException(
                            "رکورد تاریخچه قیمت باید فعال و غیرآرشیوی باشد.");
                    }
                }
            }
        }

        // ==========================================
        // Dynamic Product Attributes Configuration
        // ==========================================

        private static void ConfigureProductAttributes(
            ModelBuilder builder)
        {
            // ======================================
            // ProductAttribute
            // ======================================

            builder.Entity<ProductAttribute>(entity =>
            {
                // جلوگیری از تعریف کد ویژگی تکراری
                entity.HasIndex(a => a.Code)
                    .IsUnique();

                // ایندکس برای فیلترگذاری
                entity.HasIndex(a => new
                {
                    a.IsFilterable,
                    a.IsActive,
                    a.IsDeleted
                });
            });


            // ======================================
            // ProductAttributeValue
            // ======================================

            builder.Entity<ProductAttributeValue>(entity =>
            {
                entity.HasOne(v => v.ProductAttribute)
                    .WithMany(a => a.AttributeValues)
                    .HasForeignKey(v => v.ProductAttributeId)
                    .OnDelete(DeleteBehavior.Restrict);


                // جلوگیری از ثبت مقدار تکراری در یک ویژگی
                entity.HasIndex(v => new
                {
                    v.ProductAttributeId,
                    v.Code
                })
                .IsUnique();


                // کلید جایگزین برای تضمین صحت ارتباط
                // مقدار ویژگی با نوع ویژگی
                entity.HasAlternateKey(v => new
                {
                    v.ProductAttributeId,
                    v.Id
                });


                entity.HasIndex(v => new
                {
                    v.ProductAttributeId,
                    v.IsActive,
                    v.IsDeleted
                });
            });


            // ======================================
            // VariantAttributeValue
            // ======================================

            builder.Entity<VariantAttributeValue>(entity =>
            {
                // ارتباط با تنوع محصول
                entity.HasOne(v => v.ProductVariant)
                    .WithMany(p => p.VariantAttributeValues)
                    .HasForeignKey(v => v.ProductVariantId)
                    .OnDelete(DeleteBehavior.Restrict);


                // ارتباط با نوع ویژگی
                entity.HasOne(v => v.ProductAttribute)
                    .WithMany()
                    .HasForeignKey(v => v.ProductAttributeId)
                    .OnDelete(DeleteBehavior.Restrict);


                // ارتباط ترکیبی با مقدار ویژگی
                entity.HasOne(v => v.ProductAttributeValue)
                    .WithMany(a => a.VariantAttributeValues)
                    .HasForeignKey(v => new
                    {
                        v.ProductAttributeId,
                        v.ProductAttributeValueId
                    })
                    .HasPrincipalKey(a => new
                    {
                        a.ProductAttributeId,
                        a.Id
                    })
                    .OnDelete(DeleteBehavior.Restrict);


                // هر تنوع فقط یک مقدار فعال از هر نوع ویژگی
                entity.HasIndex(v => new
                {
                    v.ProductVariantId,
                    v.ProductAttributeId
                })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");


                // ایندکس برای جستجوی محصولات بر اساس ویژگی
                entity.HasIndex(v => new
                {
                    v.ProductAttributeValueId,
                    v.ProductVariantId
                });
            });

            // ==========================================
            // ProductAttributeAssignment
            // ==========================================

            builder.Entity<ProductAttributeAssignment>(entity =>
            {
                // ======================================
                // Product Relation
                // ======================================

                entity.HasOne(a => a.Product)
                    .WithMany(p => p.ProductAttributeAssignments)
                    .HasForeignKey(a => a.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);


                // ======================================
                // ProductAttribute Relation
                // ======================================

                entity.HasOne(a => a.ProductAttribute)
                    .WithMany(p => p.ProductAttributeAssignments)
                    .HasForeignKey(a => a.ProductAttributeId)
                    .OnDelete(DeleteBehavior.Restrict);


                // ======================================
                // ProductAttributeValue Relation
                // ======================================

                entity.HasOne(a => a.ProductAttributeValue)
                    .WithMany(v => v.ProductAttributeAssignments)
                    .HasForeignKey(a => new
                    {
                        a.ProductAttributeId,
                        a.ProductAttributeValueId
                    })
                    .HasPrincipalKey(v => new
                    {
                        v.ProductAttributeId,
                        v.Id
                    })
                    .OnDelete(DeleteBehavior.Restrict);


                // ======================================
                // Unique Attribute Assignment
                // ======================================

                entity.HasIndex(a => new
                {
                    a.ProductId,
                    a.ProductAttributeId,
                    a.ProductAttributeValueId
                })
                .IsUnique();


                // ======================================
                // Product Attribute Index
                // ======================================

                entity.HasIndex(a => new
                {
                    a.ProductId,
                    a.ProductAttributeId,
                    a.IsDeleted,
                    a.IsActive
                });


                // ======================================
                // Storefront Filtering Index
                // ======================================

                entity.HasIndex(a => new
                {
                    a.ProductAttributeValueId,
                    a.IsDeleted,
                    a.IsActive,
                    a.ProductId
                });
            });
        }

        private static void ConfigureGlobalQueryFilters(ModelBuilder builder)
        {
            foreach (var entityType in
                     builder.Model.GetEntityTypes().ToList())
            {
                if (!typeof(BaseEntity)
                    .IsAssignableFrom(entityType.ClrType))
                {
                    continue;
                }

                var parameter =
                    Expression.Parameter(
                        entityType.ClrType,
                        "e"
                    );

                var propertyMethod =
                    typeof(EF)
                        .GetMethods()
                        .Single(m =>
                            m.Name == nameof(EF.Property)
                            && m.IsGenericMethodDefinition
                            && m.GetParameters().Length == 2
                        )
                        .MakeGenericMethod(typeof(bool));

                var isDeletedProperty =
                    Expression.Call(
                        propertyMethod,
                        parameter,
                        Expression.Constant(
                            nameof(BaseEntity.IsDeleted)
                        )
                    );

                var condition =
                    Expression.Equal(
                        isDeletedProperty,
                        Expression.Constant(false)
                    );

                var lambda =
                    Expression.Lambda(
                        condition,
                        parameter
                    );

                builder.Entity(entityType.ClrType)
                    .HasQueryFilter(lambda);
            }
        }

        // =====================================
        // RowVersion Configuration
        // =====================================

        private static void ConfigureRowVersions(
            ModelBuilder builder)
        {
            foreach (var entityType in
                     builder.Model.GetEntityTypes().ToList())
            {
                if (!typeof(BaseEntity)
                    .IsAssignableFrom(entityType.ClrType))
                {
                    continue;
                }

                builder.Entity(entityType.ClrType)
                    .Property<byte[]>(
                        nameof(BaseEntity.RowVersion)
                    )
                    .IsRowVersion();
            }
        }

        // =====================================
        // SaveChangesAsync
        // =====================================

        public override Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            return SaveChangesAsync(
                true,
                cancellationToken
            );
        }

        public override Task<int> SaveChangesAsync(
            bool acceptAllChangesOnSuccess,
            CancellationToken cancellationToken = default)
        {
            ProcessSaveData();

            return base.SaveChangesAsync(
                acceptAllChangesOnSuccess,
                cancellationToken
            );
        }

        // =====================================
        // SaveChanges
        // =====================================

        public override int SaveChanges()
        {
            return SaveChanges(true);
        }

        public override int SaveChanges(
            bool acceptAllChangesOnSuccess)
        {
            ProcessSaveData();

            return base.SaveChanges(
                acceptAllChangesOnSuccess
            );
        }

        // =====================================
        // OTP Configuration
        // =====================================

        public class OtpCodeConfiguration
            : IEntityTypeConfiguration<OtpCode>
        {
            public void Configure(
                EntityTypeBuilder<OtpCode> builder)
            {
                builder.HasIndex(o => new
                {
                    o.MobileNumber,
                    o.Code,
                    o.IsUsed
                });
            }
        }

        // =====================================
        // Central Save Processor
        // =====================================

        private void ProcessSaveData()
        {
            ChangeTracker.DetectChanges();

            // محافظت از تاریخچه گردش انبار
            ProtectInventoryLedger();

            // محافظت از سوابق رزرو موجودی
            ProtectInventoryReservations();

            // محافظت از تاریخچه تغییرات قیمت
            ProtectProductPriceHistory();

            // ==========================================
            // Automatic Discount State Protection
            // ==========================================
            ProtectAutomaticDiscountStates();

            // ==========================================
            // Protect Order Status History
            // ==========================================
            ProtectOrderStatusHistory();
            ProtectPaymentRecords();

            var now = DateTime.UtcNow;

            var entries = ChangeTracker
                .Entries<BaseEntity>()
                .Where(e =>
                    e.State == EntityState.Added ||
                    e.State == EntityState.Modified ||
                    e.State == EntityState.Deleted
                )
                .ToList();

            foreach (var entry in entries)
            {
                var entity = entry.Entity;

                switch (entry.State)
                {
                    // =====================================
                    // Added
                    // =====================================

                    case EntityState.Added:

                        entity.CreatedAt = now;

                        entity.IsDeleted = false;

                        entity.DeletedAt = null;

                        break;

                    // =====================================
                    // Modified
                    // =====================================

                    case EntityState.Modified:

                        entity.UpdatedAt = now;

                        // تاریخ ایجاد نباید تغییر کند
                        entry.Property(
                            nameof(BaseEntity.CreatedAt)
                        ).IsModified = false;

                        // RowVersion توسط SQL Server مدیریت می‌شود
                        entry.Property(
                            nameof(BaseEntity.RowVersion)
                        ).IsModified = false;

                        if (entity.IsDeleted)
                        {
                            entity.IsActive = false;

                            entity.DeletedAt ??= now;
                        }
                        else
                        {
                            // بازیابی از آرشیو
                            entity.DeletedAt = null;
                        }

                        break;

                    // =====================================
                    // Deleted
                    // =====================================

                    case EntityState.Deleted:

                        /*
                         * حذف فیزیکی ممنوع است.
                         *
                         * حتی اگر کد قدیمی HardDelete
                         * را فراخوانی کرده باشد،
                         * این بخش عملیات را منطقی می‌کند.
                         */

                        entry.State = EntityState.Modified;

                        entity.IsDeleted = true;

                        entity.IsActive = false;

                        entity.DeletedAt ??= now;

                        entity.UpdatedAt = now;

                        // تاریخ ایجاد حفظ شود
                        entry.Property(
                            nameof(BaseEntity.CreatedAt)
                        ).IsModified = false;

                        // RowVersion توسط SQL Server تولید می‌شود
                        entry.Property(
                            nameof(BaseEntity.RowVersion)
                        ).IsModified = false;

                        break;
                }
            }
        }
    }
}
