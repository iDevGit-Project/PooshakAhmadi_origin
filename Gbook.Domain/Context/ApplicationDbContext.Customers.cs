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
        // Customer Management DbSets
        // ==========================================

        public DbSet<Customer> Customers
        { get; set; } = null!;

        public DbSet<CustomerAddress> CustomerAddresses
        { get; set; } = null!;


        // ==========================================
        // Customer Management Configuration
        // ==========================================

        private static void ConfigureCustomers(
            ModelBuilder builder)
        {
            // ======================================
            // Customer Configuration
            // ======================================

            builder.Entity<Customer>(entity =>
            {
                // ==================================
                // Table & Check Constraints
                // ==================================

                entity.ToTable("Customers", table =>
                {
                    table.HasCheckConstraint(
                        "CK_Customers_Code",
                        "LEN(LTRIM(RTRIM([CustomerCode]))) > 0");

                    table.HasCheckConstraint(
                        "CK_Customers_Type",
                        "[CustomerType] IN (1, 2)");

                    table.HasCheckConstraint(
                        "CK_Customers_Gender",
                        "[Gender] IN (0, 1, 2)");

                    table.HasCheckConstraint(
                        "CK_Customers_CompanyName",
                        "[CustomerType] = 1 OR " +
                        "([CompanyName] IS NOT NULL AND " +
                        "LEN(LTRIM(RTRIM([CompanyName]))) > 0)");
                });


                // ==================================
                // Primary Key
                // ==================================

                entity.HasKey(x => x.Id);


                // ==================================
                // Identity User Relation
                // ==================================

                entity.HasOne(x => x.User)
                    .WithOne()
                    .HasForeignKey<Customer>(x => x.UserId)
                    .OnDelete(DeleteBehavior.Restrict);


                // ==================================
                // Unique Customer Code
                // ==================================

                entity.HasIndex(x => x.CustomerCode)
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_Customers_CustomerCode");


                // ==================================
                // Unique Identity Relation
                // ==================================

                entity.HasIndex(x => x.UserId)
                    .IsUnique()
                    .HasFilter("[UserId] IS NOT NULL")
                    .HasDatabaseName(
                        "UX_Customers_UserId");


                // ==================================
                // Customer Search Indexes
                // ==================================

                entity.HasIndex(x => x.MobileNumber);

                entity.HasIndex(x => x.Email);

                entity.HasIndex(x => x.NationalCode);

                entity.HasIndex(x => new
                {
                    x.LastName,
                    x.FirstName
                });

                entity.HasIndex(x => new
                {
                    x.IsDeleted,
                    x.IsActive
                });


                // ==================================
                // Holoo Customer Mapping
                // ==================================

                entity.HasIndex(x => x.HolooCustomerCode)
                    .IsUnique()
                    .HasFilter(
                        "[HolooCustomerCode] IS NOT NULL")
                    .HasDatabaseName(
                        "UX_Customers_HolooCustomerCode");


                // ==================================
                // Enum Configuration
                // ==================================

                entity.Property(x => x.CustomerType)
                    .HasConversion<int>();

                entity.Property(x => x.Gender)
                    .HasConversion<int>();


                // ==================================
                // Optimistic Concurrency
                // ==================================

                entity.Property(x => x.RowVersion)
                    .IsRowVersion();
            });


            // ======================================
            // Customer Address Configuration
            // ======================================

            builder.Entity<CustomerAddress>(entity =>
            {
                // ==================================
                // Table & Check Constraints
                // ==================================

                entity.ToTable(
                    "CustomerAddresses",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_CustomerAddresses_Type",
                            "[AddressType] IN (1, 2, 99)");

                        table.HasCheckConstraint(
                            "CK_CustomerAddresses_Default",
                            "[IsDefault] = 0 OR " +
                            "([IsActive] = 1 AND [IsDeleted] = 0)");

                        table.HasCheckConstraint(
                            "CK_CustomerAddresses_Latitude",
                            "[Latitude] IS NULL OR " +
                            "[Latitude] BETWEEN -90 AND 90");

                        table.HasCheckConstraint(
                            "CK_CustomerAddresses_Longitude",
                            "[Longitude] IS NULL OR " +
                            "[Longitude] BETWEEN -180 AND 180");

                        table.HasCheckConstraint(
                            "CK_CustomerAddresses_Coordinates",
                            "([Latitude] IS NULL AND [Longitude] IS NULL) OR " +
                            "([Latitude] IS NOT NULL AND [Longitude] IS NOT NULL)");
                    });


                // ==================================
                // Primary Key
                // ==================================

                entity.HasKey(x => x.Id);


                // ==================================
                // Customer Relation
                // ==================================

                entity.HasOne(x => x.Customer)
                    .WithMany(x => x.Addresses)
                    .HasForeignKey(x => x.CustomerId)
                    .OnDelete(DeleteBehavior.Restrict);


                // ==================================
                // Unique Default Address
                // ==================================

                entity.HasIndex(x => x.CustomerId)
                    .IsUnique()
                    .HasFilter("[IsDefault] = 1")
                    .HasDatabaseName(
                        "UX_CustomerAddresses_Default");


                // ==================================
                // Query Optimization
                // ==================================

                entity.HasIndex(x => new
                {
                    x.CustomerId,
                    x.IsDeleted,
                    x.IsActive
                });

                entity.HasIndex(x => new
                {
                    x.Province,
                    x.City
                });


                // ==================================
                // Coordinates Precision
                // ==================================

                entity.Property(x => x.Latitude)
                    .HasPrecision(9, 6);

                entity.Property(x => x.Longitude)
                    .HasPrecision(9, 6);


                // ==================================
                // Enum Configuration
                // ==================================

                entity.Property(x => x.AddressType)
                    .HasConversion<int>();


                // ==================================
                // Optimistic Concurrency
                // ==================================

                entity.Property(x => x.RowVersion)
                    .IsRowVersion();
            });
        }
    }
}
