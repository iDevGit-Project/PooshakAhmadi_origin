using Gbook.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Gbook.Domain.Context;

public partial class ApplicationDbContext
{
    public DbSet<ProductFestivalPeriod> ProductFestivalPeriods => Set<ProductFestivalPeriod>();

    private static void ConfigureFestivalPeriods(ModelBuilder builder)
    {
        builder.Entity<ProductFestivalPeriod>(period =>
        {
            period.ToTable("ProductFestivalPeriods", table =>
            {
                table.HasCheckConstraint("CK_ProductFestivalPeriods_Percentage", "[Percentage] > 0 AND [Percentage] < 100");
                table.HasCheckConstraint("CK_ProductFestivalPeriods_Period", "[StartsAtUtc] < [EndsAtUtc]");
            });
            period.Property(p => p.Percentage).HasPrecision(4, 2);
            period.HasOne(p => p.Product).WithMany().HasForeignKey(p => p.ProductId).OnDelete(DeleteBehavior.Cascade);
            period.HasIndex(p => new { p.ProductId, p.StartsAtUtc });
        });
    }
}
