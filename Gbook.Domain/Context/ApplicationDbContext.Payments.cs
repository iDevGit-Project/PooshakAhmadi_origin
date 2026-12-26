using System;
using System.Linq;
using Gbook.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Gbook.Domain.Context;

public partial class ApplicationDbContext
{
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<PaymentTransactionHistory> PaymentTransactionHistories => Set<PaymentTransactionHistory>();

    private static void ConfigurePayments(ModelBuilder builder)
    {
        builder.Entity<PaymentTransaction>(p =>
        {
            p.ToTable("PaymentTransactions", t =>
            {
                t.HasCheckConstraint("CK_PaymentTransactions_Amount",
                    "[Currency] = 'IRR' AND [OrderAmount] > 0 AND [Amount] = [OrderAmount] * 10 AND [Fee] >= 0");
                t.HasCheckConstraint("CK_PaymentTransactions_Counts", "[InquiryCount] >= 0 AND [VerificationCount] >= 0");
                t.HasCheckConstraint("CK_PaymentTransactions_Status", "[Status] BETWEEN 1 AND 12");
                t.HasCheckConstraint("CK_PaymentTransactions_Verified",
                    "([Status] NOT IN (6,7) AND [VerifiedAt] IS NULL) OR ([VerifiedAt] IS NOT NULL AND LEN(ISNULL([RefId], '')) > 0)");
                t.HasCheckConstraint("CK_PaymentTransactions_Completed",
                    "[Status] <> 7 OR ([FinalizedAt] IS NOT NULL AND [FinalizedAt] >= [VerifiedAt])");
                t.HasCheckConstraint("CK_PaymentTransactions_Dates",
                    "[ExpiresAt] > [CreatedAt] AND [RequestedAt] >= [CreatedAt] AND [CallbackAt] >= [CreatedAt] " +
                    "AND [VerifiedAt] >= [CreatedAt] AND [FinalizedAt] >= [CreatedAt] AND [NextInquiryAt] >= [LastInquiryAt]");
                t.HasCheckConstraint("CK_PaymentTransactions_Identifiers",
                    "[OperationId] <> '00000000-0000-0000-0000-000000000000' AND LEN([Gateway]) > 0 " +
                    "AND LEN([Authority]) > 0 AND LEN([RefId]) > 0");
                t.HasCheckConstraint("CK_PaymentTransactions_MaskedPan", "[CardPan] LIKE '%*%'");
            });

            p.Property(x => x.RowVersion).IsRowVersion().IsRequired();
            p.Property(x => x.OrderAmount).HasPrecision(18, 2);
            p.Property(x => x.Currency).HasColumnType("char(3)").IsRequired();
            p.Property(x => x.Gateway).IsUnicode(false).HasMaxLength(32).IsRequired();
            p.Property(x => x.Authority).IsUnicode(false).HasMaxLength(128);
            p.Property(x => x.RefId).IsUnicode(false).HasMaxLength(100);
            p.Property(x => x.FeeType).IsUnicode(false).HasMaxLength(32);
            p.Property(x => x.CardPan).IsUnicode(false).HasMaxLength(32);
            p.Property(x => x.CardHash).IsUnicode(false).HasMaxLength(128);
            p.Property(x => x.GatewayMessage).HasMaxLength(500);
            p.Property(x => x.CallbackStatus).IsUnicode(false).HasMaxLength(32);

            p.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            p.HasIndex(x => x.OperationId).IsUnique();
            p.HasIndex(x => new { x.Gateway, x.IsSandbox, x.Authority }).IsUnique().HasFilter("[Authority] IS NOT NULL");
            p.HasIndex(x => new { x.Gateway, x.IsSandbox, x.RefId }).IsUnique().HasFilter("[RefId] IS NOT NULL");
            p.HasIndex(x => new { x.OrderId, x.CreatedAt });
            p.HasIndex(x => x.OrderId, "UX_PaymentTransactions_CompletedOrder").IsUnique().HasFilter("[Status] = 7");
            p.HasIndex(x => x.OrderId, "UX_PaymentTransactions_ActiveOrder").IsUnique().HasFilter("[Status] IN (1,2,3,4,5,6,11)");
            p.HasIndex(x => new { x.Status, x.NextInquiryAt });
            p.HasIndex(x => new { x.Gateway, x.IsSandbox, x.CreatedAt });
        });

        builder.Entity<PaymentTransactionHistory>(h =>
        {
            h.ToTable("PaymentTransactionHistories", t =>
            {
                t.HasCheckConstraint("CK_PaymentTransactionHistories_Event",
                    "[EventId] <> '00000000-0000-0000-0000-000000000000' AND [EventType] BETWEEN 1 AND 20");
                t.HasCheckConstraint("CK_PaymentTransactionHistories_Status",
                    "[PreviousStatus] BETWEEN 1 AND 12 AND [NewStatus] BETWEEN 1 AND 12");
                t.HasCheckConstraint("CK_PaymentTransactionHistories_Actor", "[ActorType] BETWEEN 1 AND 4");
            });
            h.Property(x => x.RowVersion).IsRowVersion().IsRequired();
            h.Property(x => x.GatewayStatus).IsUnicode(false).HasMaxLength(32);
            h.Property(x => x.Description).HasMaxLength(1000);
            h.HasOne(x => x.PaymentTransaction).WithMany(x => x.History)
                .HasForeignKey(x => x.PaymentTransactionId).OnDelete(DeleteBehavior.Restrict);
            h.HasOne(x => x.ActorUser).WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.Restrict);
            h.HasIndex(x => x.EventId).IsUnique();
            h.HasIndex(x => new { x.PaymentTransactionId, x.CreatedAt, x.Id });
            h.HasIndex(x => new { x.ActorUserId, x.CreatedAt });
        });
    }

    private void ProtectPaymentRecords()
    {
        if (ChangeTracker.Entries<PaymentTransactionHistory>().Any(e =>
            e.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("ویرایش یا حذف تاریخچه پرداخت مجاز نیست.");

        if (ChangeTracker.Entries<PaymentTransaction>().Any(e =>
            e.State == EntityState.Deleted || e.Entity.IsDeleted || e.Entity.DeletedAt.HasValue))
            throw new InvalidOperationException("حذف تراکنش پرداخت مجاز نیست.");
    }
}
