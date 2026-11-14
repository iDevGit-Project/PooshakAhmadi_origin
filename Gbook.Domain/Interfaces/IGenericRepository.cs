using Gbook.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Domain.Interfaces
{
    public interface IGenericRepository<T> where T : BaseEntity
    {
        // خواندن داده‌ها
        Task<T?> GetByIdAsync(int id, bool ignoreQueryFilters = false);
        Task<IEnumerable<T>> GetAllAsync(Expression<Func<T, bool>> filter = null, Func<IQueryable<T>, IOrderedQueryable<T>> orderBy = null, string includeProperties = "", bool ignoreQueryFilters = false);
        Task<T> GetAsync(Expression<Func<T, bool>> filter, string includeProperties = "", bool ignoreQueryFilters = false);

        // کوئری‌گیری پیشرفته با قابلیت فیلترگذاری و Include کردن روابط (Eager Loading)
        Task<IReadOnlyList<T>> FindAsync(
            Expression<Func<T, bool>>? predicate = null,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            string? includeString = null,
            bool disableTracking = true,
            bool ignoreQueryFilters = false);

            Task<IReadOnlyList<T>> FindAsync(
            Expression<Func<T, bool>>? predicate = null,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            List<Expression<Func<T, object>>>? includes = null,
            bool disableTracking = true,
            bool ignoreQueryFilters = false);

        // عملیات تغییر داده‌ها
        Task<T> AddAsync(T entity);
        Task AddRangeAsync(IEnumerable<T> entities);

        // آپدیت و حذف
        void Update(T entity);
        void Delete(T entity);
        void HardDelete(T entity);
        Task DeleteByIdAsync(int id);
        IQueryable<T> GetQueryable();
    }
}
