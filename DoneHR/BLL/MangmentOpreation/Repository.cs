using System.Linq.Expressions;
using DAL;
using Microsoft.EntityFrameworkCore;

namespace BLL.MangmentOpreation
{
    /// <summary>
    /// Generic repository with the method names of Done, so code copied from Done fits.
    /// Queries are not tracked by default (set on the context); Update attaches the entity.
    /// </summary>
    public interface IRepository<TEntity> where TEntity : class
    {
        Task<IReadOnlyList<TEntity>> GetAllAsyncWithIncludeWithoutFiltering(Func<IQueryable<TEntity>, IQueryable<TEntity>>? include = null);
        Task<TEntity?> GetByIdAsync(params object[] id);
        Task<TEntity?> FindEntityByAsync(Expression<Func<TEntity, bool>> predicate);
        Task<bool> AddAsync(TEntity entity);
        Task AddRangeAsync(List<TEntity> entities);
        bool Update(TEntity entity);
        bool Remove(TEntity entity);
        bool RemoveRange(IEnumerable<TEntity> entities);
        IQueryable<TEntity> IQueryable(Expression<Func<TEntity, bool>> predicate);
        IQueryable<TEntity> IQueryable();
        Task<int> Count();
        TEntity? FirstOrDefault();
        Task<TEntity?> FirstOrDefaultAsync();
    }

    public class Repository<TEntity> : IRepository<TEntity> where TEntity : class
    {
        private readonly Context _dbContext;
        private readonly DbSet<TEntity> _dbSet;

        public Repository(IUnitOfWork unitOfWork)
        {
            _dbContext = unitOfWork.DbContext;
            _dbSet = _dbContext.Set<TEntity>();
        }

        public async Task<TEntity?> GetByIdAsync(params object[] id) => await _dbSet.FindAsync(id);

        public async Task<TEntity?> FindEntityByAsync(Expression<Func<TEntity, bool>> predicate) =>
            await _dbSet.Where(predicate).FirstOrDefaultAsync();

        public async Task<bool> AddAsync(TEntity entity)
        {
            await _dbSet.AddAsync(entity);
            return true;
        }

        public async Task AddRangeAsync(List<TEntity> entities) => await _dbSet.AddRangeAsync(entities);

        public bool Update(TEntity entity)
        {
            var entry = _dbContext.Entry(entity);
            if (entry.State == EntityState.Detached || entry.State == EntityState.Modified)
                _dbSet.Update(entity);
            return true;
        }

        public bool Remove(TEntity entity)
        {
            _dbSet.Remove(entity);
            return true;
        }

        public bool RemoveRange(IEnumerable<TEntity> entities)
        {
            _dbSet.RemoveRange(entities);
            return true;
        }

        public IQueryable<TEntity> IQueryable(Expression<Func<TEntity, bool>> predicate) => _dbSet.Where(predicate);

        public IQueryable<TEntity> IQueryable() => _dbSet;

        public async Task<int> Count() => await _dbSet.CountAsync();

        public TEntity? FirstOrDefault() => _dbSet.FirstOrDefault();

        public async Task<TEntity?> FirstOrDefaultAsync() => await _dbSet.FirstOrDefaultAsync();

        public async Task<IReadOnlyList<TEntity>> GetAllAsyncWithIncludeWithoutFiltering(Func<IQueryable<TEntity>, IQueryable<TEntity>>? include = null)
        {
            IQueryable<TEntity> query = _dbSet;
            if (include != null)
                query = include(query);
            return await query.ToListAsync();
        }
    }
}
