using Gbook.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Domain.Interfaces
{
    public interface IUnitOfWork : IDisposable
    {
        // متدی برای دسترسی داینامیک به ریپازیتوری هر Entity
        IGenericRepository<TEntity> Repository<TEntity>() where TEntity : BaseEntity;

        // ذخیره تمام تغییرات در دیتابیس به صورت یکپارچه
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

        // متد بکاپ‌گیری
        Task BackupDatabaseAsync(string backupPath, CancellationToken cancellationToken = default);
    }
}
