using Gbook.Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace Gbook.Domain.Context
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, int>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<Category> Categories { get; set; }
        public DbSet<Brand> Brands { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<ProductImage> ProductImages { get; set; }
        public DbSet<ProductFeature> ProductFeatures { get; set; }
        public DbSet<ProductReview> ProductReviews { get; set; }
        public DbSet<SpecialOffer> SpecialOffers { get; set; }
        public DbSet<Slider> Sliders { get; set; }
        public DbSet<Banner> Banners { get; set; }
        public DbSet<BlogPost> BlogPosts { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }
        public DbSet<OtpCode> OtpCodes { get; set; } // اضافه شد
        public DbSet<DeveloperNote> DeveloperNotes { get; set; }
        public DbSet<SiteSetting> SiteSettings { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            // این خط برای مقداردهی جداول پایه Identity کاملاً ضروری است
            base.OnModelCreating(builder);

            // پیکربندی کلید ترکیبی برای جدول واسط ProductAuthor
            builder.Entity<ProductAuthor>()
                .HasKey(pa => new { pa.ProductId, pa.AuthorId });

            // پیکربندی رابطه One-to-One برای پیشنهاد شگفت‌انگیز
            builder.Entity<Product>()
                .HasOne(p => p.SpecialOffer)
                .WithOne(s => s.Product)
                .HasForeignKey<SpecialOffer>(s => s.ProductId);

            // جلوگیری از Cascade Delete در سفارشات برای حفظ تاریخچه فاکتورها در صورت حذف محصول
            builder.Entity<OrderItem>()
                .HasOne(oi => oi.Product)
                .WithMany()
                .HasForeignKey(oi => oi.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ProductFeature>()
                .HasOne(pf => pf.Product)
                .WithMany(p => p.ProductFeatures)
                .HasForeignKey(pf => pf.ProductId)
                .OnDelete(DeleteBehavior.Cascade); // در صورت حذف محصول، ویژگی‌های آن نیز از دیتابیس حذف شوند

            // پیکربندی رابطه کاربر و رفرش توکن‌ها (اصلاح شد به ApplicationUser)
            builder.Entity<RefreshToken>()
                .HasOne(rt => rt.User)
                .WithMany(u => u.RefreshTokens)
                .HasForeignKey(rt => rt.UserId)
                .OnDelete(DeleteBehavior.Cascade); // با حذف فیزیکی کاربر، توکن‌های او نیز حذف شوند

            // تنظیمات اعشاری (Decimal) برای جلوگیری از خطای Warning در دیتابیس
            builder.Entity<Product>().Property(p => p.Price).HasColumnType("decimal(18,2)");
            builder.Entity<Product>().Property(p => p.DiscountedPrice).HasColumnType("decimal(18,2)");
            builder.Entity<SpecialOffer>().Property(s => s.SpecialPrice).HasColumnType("decimal(18,2)");
            builder.Entity<Order>().Property(o => o.TotalAmount).HasColumnType("decimal(18,2)");
            builder.Entity<OrderItem>().Property(oi => oi.Price).HasColumnType("decimal(18,2)");

            // اعمال کانفیگ OtpCode
            builder.ApplyConfiguration(new OtpCodeConfiguration());

            // اعمال فیلتر سراسری برای تمام موجودیت‌هایی که از BaseEntity ارث‌بری می‌کنند
            foreach (var entityType in builder.Model.GetEntityTypes())
            {
                if (typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
                {
                    var parameter = System.Linq.Expressions.Expression.Parameter(entityType.ClrType, "e");
                    var propertyMethodInfo = typeof(EF).GetMethod("Property").MakeGenericMethod(typeof(bool));
                    var isDeletedProperty = System.Linq.Expressions.Expression.Call(propertyMethodInfo, parameter, System.Linq.Expressions.Expression.Constant("IsDeleted"));
                    var compareExpression = System.Linq.Expressions.Expression.MakeBinary(System.Linq.Expressions.ExpressionType.Equal, isDeletedProperty, System.Linq.Expressions.Expression.Constant(false));
                    var lambda = System.Linq.Expressions.Expression.Lambda(compareExpression, parameter);

                    builder.Entity(entityType.ClrType).HasQueryFilter(lambda);
                }
            }
        }

        // اورراید کردن متد SaveChangesAsync برای تبدیل Hard Delete به Soft Delete
        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            ProcessSaveData();
            return base.SaveChangesAsync(cancellationToken);
        }

        public override int SaveChanges()
        {
            ProcessSaveData();
            return base.SaveChanges();
        }

        public class OtpCodeConfiguration : IEntityTypeConfiguration<OtpCode>
        {
            public void Configure(EntityTypeBuilder<OtpCode> builder)
            {
                // ایندکس برای جستجوی سریعتر هنگام اعتبارسنجی کد
                builder.HasIndex(o => new { o.MobileNumber, o.Code, o.IsUsed });
            }
        }

        private void ProcessSaveData()
        {
            var entries = ChangeTracker.Entries()
                .Where(e => e.Entity is BaseEntity && (e.State == EntityState.Deleted || e.State == EntityState.Modified || e.State == EntityState.Added));

            foreach (var entry in entries)
            {
                var entity = (BaseEntity)entry.Entity;

                switch (entry.State)
                {
                    case EntityState.Added:
                        entity.CreatedAt = DateTime.Now;
                        entity.IsDeleted = false;
                        break;

                    case EntityState.Modified:
                        entity.UpdatedAt = DateTime.Now;
                        break;

                    case EntityState.Deleted:
                        // چک کردن اینکه آیا حذف باید فیزیکی باشد یا منطقی
                        if (entity.IsPermanentDeleted)
                        {
                            // اگر IsPermanentDeleted درست باشد، هیچ کاری نمی‌کنیم تا رکورد واقعاً حذف شود
                            break;
                        }

                        // در غیر این صورت (حذف منطقی / Soft Delete)
                        entry.State = EntityState.Modified;
                        entity.IsDeleted = true;
                        entity.IsActive = false;
                        entity.UpdatedAt = DateTime.Now;
                        break;
                }
            }
        }
    }
}
