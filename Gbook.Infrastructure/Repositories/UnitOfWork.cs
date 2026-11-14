using Gbook.Domain.Context;
using Gbook.Domain.Entities;
using Gbook.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Infrastructure.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;
        private Hashtable _repositories;

        public UnitOfWork(ApplicationDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public IGenericRepository<TEntity> Repository<TEntity>() where TEntity : BaseEntity
        {
            if (_repositories == null)
                _repositories = new Hashtable();

            var type = typeof(TEntity).Name;

            // اگر ریپازیتوری این Entity قبلاً در این تراکنش ساخته نشده بود، آن را می‌سازد
            if (!_repositories.ContainsKey(type))
            {
                var repositoryType = typeof(GenericRepository<>);
                var repositoryInstance = Activator.CreateInstance(repositoryType.MakeGenericType(typeof(TEntity)), _context);

                _repositories.Add(type, repositoryInstance);
            }

            return (IGenericRepository<TEntity>)_repositories[type];
        }

        public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            // فراخوانی SaveChangesAsync در DbContext که قبلاً منطق Soft Delete و تاریخ‌ها در آن Override شده است
            return await _context.SaveChangesAsync(cancellationToken);
        }

        public void Dispose()
        {
            _context.Dispose();
            GC.SuppressFinalize(this);
        }

        public async Task BackupDatabaseAsync(string backupPath, CancellationToken cancellationToken = default)
        {
            // استخراج نام دیتابیس به صورت داینامیک از کانکشن استرینگ
            var databaseName = _context.Database.GetDbConnection().Database;

            // دستور T-SQL برای بکاپ. 
            // نکته امنیتی: در دستور BACKUP امکان استفاده از پارامترهای استاندارد SQL (مثل @path) وجود ندارد،
            // بنابراین مقادیر باید در رشته قرار گیرند. مسیر ارسالی باید در سطح کنترلر اعتبارسنجی شود.
            var sqlCommand = $"BACKUP DATABASE [{databaseName}] TO DISK = '{backupPath}' WITH FORMAT, MEDIANAME = 'DBBackups', NAME = 'Full Backup of {databaseName}';";

            // اجرای دستور خام (بدون ردیابی تغییرات و مستقل از Entity ها)
            await _context.Database.ExecuteSqlRawAsync(sqlCommand, cancellationToken);
        }
    }
}
