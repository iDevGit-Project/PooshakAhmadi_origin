using Gbook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using PooshakAhmadi.Domain.Entities;
using PooshakAhmadi.Domain.Enums;

namespace Gbook.Domain.Context;

public partial class ApplicationDbContext
{
    public DbSet<ProductSalePack> ProductSalePacks => Set<ProductSalePack>();

    private static void ConfigureSaleModes(ModelBuilder builder)
    {
        builder.Entity<Product>().Property(x => x.RetailSaleEnabled).HasDefaultValue(true);
        builder.Entity<ProductVariant>().Property(x => x.WholesaleUnitPrice).HasPrecision(18, 2);
        builder.Entity<OrderItem>().Property(x => x.SaleMode).HasDefaultValue(SaleMode.Retail).HasSentinel((SaleMode)0);
        builder.Entity<OrderItem>().Property(x => x.PackTitle).HasMaxLength(200);
        builder.Entity<ProductSalePack>(pack =>
        {
            pack.ToTable("ProductSalePacks", t => t.HasCheckConstraint("CK_ProductSalePacks_Price", "[Price] > 0"));
            pack.Property(x => x.Title).HasMaxLength(200).IsRequired();
            pack.Property(x => x.Price).HasPrecision(18, 2);
            pack.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
            pack.HasMany(x => x.Components).WithOne().HasForeignKey(x => x.ProductSalePackId);
        });
        builder.Entity<ProductSalePackComponent>(component =>
        {
            component.ToTable("ProductSalePackComponents", t =>
                t.HasCheckConstraint("CK_ProductSalePackComponents_Quantity", "[Quantity] > 0"));
            component.HasKey(x => new { x.ProductSalePackId, x.ProductVariantId });
            component.HasOne<ProductVariant>().WithMany().HasForeignKey(x => x.ProductVariantId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<OrderItemComponent>(component =>
        {
            component.ToTable("OrderItemComponents", t =>
                t.HasCheckConstraint("CK_OrderItemComponents_Quantity", "[Quantity] > 0"));
            component.HasKey(x => new { x.OrderItemId, x.ProductVariantId });
            component.Property(x => x.SKU).HasMaxLength(100).IsRequired();
            component.HasOne<WarehouseInventory>().WithMany().HasForeignKey(x => x.WarehouseInventoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
