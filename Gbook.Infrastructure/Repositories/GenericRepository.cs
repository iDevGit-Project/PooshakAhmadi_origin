#nullable enable annotations
using Gbook.Domain.Context;
using Gbook.Domain.Entities;
using Gbook.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Infrastructure.Repositories
{
    public class GenericRepository<T> : IGenericRepository<T>
        where T : BaseEntity
    {
        private readonly ApplicationDbContext _context;
        private readonly DbSet<T> _dbSet;

        public GenericRepository(ApplicationDbContext context)
        {
            _context = context
                ?? throw new ArgumentNullException(nameof(context));

            _dbSet = _context.Set<T>();
        }

        // =====================================
        // Get By Id
        // =====================================

        public async Task<T?> GetByIdAsync(
            int id,
            bool ignoreQueryFilters = false)
        {
            IQueryable<T> query = _dbSet;

            if (ignoreQueryFilters)
            {
                query = query.IgnoreQueryFilters();
            }

            return await query
                .FirstOrDefaultAsync(e => e.Id == id);
        }

        // =====================================
        // Get All - Simple
        // =====================================

        public async Task<IReadOnlyList<T>> GetAllAsync()
        {
            return await _dbSet
                .AsNoTracking()
                .ToListAsync();
        }

        // =====================================
        // Find - String Include
        // =====================================

        public async Task<IReadOnlyList<T>> FindAsync(
            Expression<Func<T, bool>>? predicate = null,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            string? includeString = null,
            bool disableTracking = true,
            bool ignoreQueryFilters = false)
        {
            IQueryable<T> query = _dbSet;

            if (ignoreQueryFilters)
                query = query.IgnoreQueryFilters();

            if (disableTracking)
                query = query.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(includeString))
                query = query.Include(includeString);

            if (predicate != null)
                query = query.Where(predicate);

            if (orderBy != null)
                return await orderBy(query).ToListAsync();

            return await query.ToListAsync();
        }

        // =====================================
        // Find - Expression Include
        // =====================================

        public async Task<IReadOnlyList<T>> FindAsync(
            Expression<Func<T, bool>>? predicate = null,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            List<Expression<Func<T, object>>>? includes = null,
            bool disableTracking = true,
            bool ignoreQueryFilters = false)
        {
            IQueryable<T> query = _dbSet;

            if (ignoreQueryFilters)
                query = query.IgnoreQueryFilters();

            if (disableTracking)
                query = query.AsNoTracking();

            if (includes != null)
            {
                query = includes.Aggregate(
                    query,
                    (current, include) => current.Include(include)
                );
            }

            if (predicate != null)
                query = query.Where(predicate);

            if (orderBy != null)
                return await orderBy(query).ToListAsync();

            return await query.ToListAsync();
        }

        // =====================================
        // Add
        // =====================================

        public async Task<T> AddAsync(T entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            await _dbSet.AddAsync(entity);

            return entity;
        }

        // =====================================
        // Add Range
        // =====================================

        public async Task AddRangeAsync(
            IEnumerable<T> entities)
        {
            ArgumentNullException.ThrowIfNull(entities);

            await _dbSet.AddRangeAsync(entities);
        }

        // =====================================
        // Update
        // =====================================

        public void Update(T entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            _context.Entry(entity).State = EntityState.Modified;
        }

        // =====================================
        // Logical Delete
        // =====================================

        public void Delete(T entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            /*
             * حذف به DbContext ارسال می‌شود.
             *
             * ApplicationDbContext در زمان SaveChanges
             * وضعیت Deleted را به Modified تبدیل می‌کند.
             *
             * بنابراین DELETE فیزیکی اجرا نمی‌شود.
             */

            _dbSet.Remove(entity);
        }

        // =====================================
        // Legacy HardDelete
        // =====================================

        /*
         * متد قدیمی برای جلوگیری از شکستن کدهای موجود
         * حفظ شده است.
         *
         * این متد دیگر حذف فیزیکی انجام نمی‌دهد.
         */

        [Obsolete(
            "HardDelete is disabled. Use Delete for logical deletion."
        )]
        public void HardDelete(T entity)
        {
            Delete(entity);
        }

        // =====================================
        // Delete By Id
        // =====================================

        public async Task DeleteByIdAsync(int id)
        {
            var entity = await GetByIdAsync(id);

            if (entity == null)
                return;

            Delete(entity);
        }

        // =====================================
        // Get All - Advanced
        // =====================================

        public async Task<IEnumerable<T>> GetAllAsync(
            Expression<Func<T, bool>> filter = null,
            Func<IQueryable<T>, IOrderedQueryable<T>> orderBy = null,
            string includeProperties = "",
            bool ignoreQueryFilters = false)
        {
            IQueryable<T> query = _dbSet;

            if (ignoreQueryFilters)
                query = query.IgnoreQueryFilters();

            if (filter != null)
                query = query.Where(filter);

            foreach (var includeProperty in includeProperties.Split(
                new char[] { ',' },
                StringSplitOptions.RemoveEmptyEntries))
            {
                query = query.Include(includeProperty);
            }

            if (orderBy != null)
                return await orderBy(query).ToListAsync();

            return await query.ToListAsync();
        }

        // =====================================
        // Get Single
        // =====================================

        public async Task<T> GetAsync(
            Expression<Func<T, bool>> filter,
            string includeProperties = "",
            bool ignoreQueryFilters = false)
        {
            IQueryable<T> query = _dbSet;

            if (ignoreQueryFilters)
                query = query.IgnoreQueryFilters();

            if (filter != null)
                query = query.Where(filter);

            foreach (var includeProperty in includeProperties.Split(
                new char[] { ',' },
                StringSplitOptions.RemoveEmptyEntries))
            {
                query = query.Include(includeProperty);
            }

            return (await query.FirstOrDefaultAsync())!;
        }

        // =====================================
        // Get Queryable
        // =====================================

        public IQueryable<T> GetQueryable()
        {
            return _dbSet.AsQueryable();
        }
    }
}