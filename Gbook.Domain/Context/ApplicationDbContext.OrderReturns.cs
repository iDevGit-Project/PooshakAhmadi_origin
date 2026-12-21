using Gbook.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Gbook.Domain.Context;

public partial class ApplicationDbContext
{
    public DbSet<OrderReturn> OrderReturns => Set<OrderReturn>();
    public DbSet<OrderReturnItem> OrderReturnItems => Set<OrderReturnItem>();
    public DbSet<OrderReturnHistory> OrderReturnHistories => Set<OrderReturnHistory>();

    private static void ConfigureOrderReturns(ModelBuilder builder)
    {
        builder.Entity<OrderReturn>(entry =>
        {
            entry.ToTable("OrderReturns", table =>
            {
                table.HasCheckConstraint("CK_OrderReturns_Status", "[Status] BETWEEN 1 AND 6");
                table.HasCheckConstraint("CK_OrderReturns_Reason", "[Reason] IN (1, 2)");
            });
            entry.Property(x => x.Note).HasMaxLength(1000);
            entry.Property(x => x.RefundReference).HasMaxLength(120);
            entry.HasIndex(x => x.OperationId).IsUnique();
            entry.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            entry.HasOne<PooshakAhmadi.Domain.Entities.Warehouse>().WithMany().HasForeignKey(x => x.ReceivingWarehouseId).OnDelete(DeleteBehavior.Restrict);
            entry.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.OrderReturnId).OnDelete(DeleteBehavior.Restrict);
            entry.HasMany(x => x.History).WithOne().HasForeignKey(x => x.OrderReturnId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<OrderReturnItem>(entry =>
        {
            entry.ToTable("OrderReturnItems", table =>
                table.HasCheckConstraint("CK_OrderReturnItems_QuantityAndAmount", "[Quantity] > 0 AND [UnitRefundAmount] >= 0"));
            entry.Property(x => x.UnitRefundAmount).HasPrecision(18, 2);
            entry.HasIndex(x => new { x.OrderReturnId, x.OrderItemId }).IsUnique();
            entry.HasOne(x => x.OrderItem).WithMany().HasForeignKey(x => x.OrderItemId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<OrderReturnHistory>(entry =>
        {
            entry.ToTable("OrderReturnHistories");
            entry.Property(x => x.Note).HasMaxLength(1000);
        });
    }
}
