using Gbook.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Gbook.Domain.Context;

public partial class ApplicationDbContext
{
    public DbSet<ShippingMethod> ShippingMethods => Set<ShippingMethod>();
    public DbSet<ShippingRate> ShippingRates => Set<ShippingRate>();

    private static void ConfigureShipping(ModelBuilder builder)
    {
        builder.Entity<ShippingMethod>(method =>
        {
            method.ToTable("ShippingMethods", table =>
                table.HasCheckConstraint("CK_ShippingMethods_DisplayOrder", "[DisplayOrder] >= 0"));
            method.Property(x => x.Name).HasMaxLength(120).IsRequired();
        });

        builder.Entity<ShippingRate>(rate =>
        {
            rate.ToTable("ShippingRates", table =>
            {
                table.HasCheckConstraint("CK_ShippingRates_Amount", "[Amount] >= 0");
                table.HasCheckConstraint("CK_ShippingRates_Destination",
                    "([Scope] = 0 AND [ProvinceCode] IS NULL AND [CityCode] IS NULL) OR " +
                    "([Scope] = 1 AND [ProvinceCode] IS NOT NULL AND [CityCode] IS NULL) OR " +
                    "([Scope] = 2 AND [ProvinceCode] IS NOT NULL AND [CityCode] IS NOT NULL)");
            });
            rate.Property(x => x.Amount).HasPrecision(16, 0);
            rate.Property(x => x.ProvinceCode).HasMaxLength(2).IsUnicode(false);
            rate.Property(x => x.CityCode).HasMaxLength(4).IsUnicode(false);
            rate.HasOne(x => x.ShippingMethod).WithMany().HasForeignKey(x => x.ShippingMethodId)
                .OnDelete(DeleteBehavior.Restrict);
            rate.HasIndex(x => new { x.ShippingMethodId, x.Scope, x.ProvinceCode, x.CityCode })
                .IsUnique().HasFilter(null);
        });
    }
}
