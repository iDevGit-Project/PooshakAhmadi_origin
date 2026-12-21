using Gbook.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Domain.Interfaces
{
    public interface IGenericRepository<T>
        where T : BaseEntity
    {
        // =====================================
        // Read Operations
        // =====================================

#nullable enable annotations
        Task<T?> GetByIdAsync(
#nullable restore annotations
            int id,
            bool ignoreQueryFilters = false
        );

        Task<IEnumerable<T>> GetAllAsync(
            Expression<Func<T, bool>> filter = null,
            Func<IQueryable<T>, IOrderedQueryable<T>> orderBy = null,
            string includeProperties = "",
            bool ignoreQueryFilters = false
        );

        Task<T> GetAsync(
            Expression<Func<T, bool>> filter,
            string includeProperties = "",
            bool ignoreQueryFilters = false
        );

        Task<IReadOnlyList<T>> FindAsync(
#nullable enable annotations
            Expression<Func<T, bool>>? predicate = null,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            string? includeString = null,
#nullable restore annotations
            bool disableTracking = true,
            bool ignoreQueryFilters = false
        );

        Task<IReadOnlyList<T>> FindAsync(
#nullable enable annotations
            Expression<Func<T, bool>>? predicate = null,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            List<Expression<Func<T, object>>>? includes = null,
#nullable restore annotations
            bool disableTracking = true,
            bool ignoreQueryFilters = false
        );

        // =====================================
        // Create Operations
        // =====================================

        Task<T> AddAsync(T entity);

        Task AddRangeAsync(IEnumerable<T> entities);

        // =====================================
        // Update Operations
        // =====================================

        void Update(T entity);

        // =====================================
        // Logical Delete Operations
        // =====================================

        void Delete(T entity);

        Task DeleteByIdAsync(int id);

        // =====================================
        // Legacy Compatibility
        // =====================================

        /*
         * برای حفظ سازگاری با کدهای قدیمی
         * این متد موقتاً باقی می‌ماند.
         *
         * پیاده‌سازی آن فقط Soft Delete خواهد بود.
         */
        [Obsolete(
            "HardDelete is disabled. Use Delete for logical deletion."
        )]
        void HardDelete(T entity);

        // =====================================
        // Query Operations
        // =====================================

        IQueryable<T> GetQueryable();
    }
}
