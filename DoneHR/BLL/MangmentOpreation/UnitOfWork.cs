using DAL;
using Helper;
using Microsoft.EntityFrameworkCore.Storage;

namespace BLL.MangmentOpreation
{
    public interface IUnitOfWork : IScopedService
    {
        Context DbContext { get; }

        Task BeginTransactionAsync();
        Task CommitAsync();
        Task RollbackAsync();

        /// <summary>
        /// Runs the work in a transaction: commits when it finishes, rolls back and rethrows when it fails.
        /// Inside a transaction already open, the work joins it and the outer call commits or rolls back.
        /// </summary>
        Task InTransactionAsync(Func<Task> work);

        Task<bool> SaveChangesAsync();
        bool SaveChanges();
        IRepository<TEntity> Repository<TEntity>() where TEntity : class;
    }

    public class UnitOfWork : IUnitOfWork
    {
        private readonly Dictionary<Type, object> _repositories = new();
        private IDbContextTransaction? _currentTransaction;

        public UnitOfWork(Context context)
        {
            DbContext = context;
        }

        public Context DbContext { get; }

        /// <summary>Starts a transaction; a call while one is open joins it.</summary>
        public async Task BeginTransactionAsync()
        {
            if (_currentTransaction != null)
                return;

            _currentTransaction = await DbContext.Database.BeginTransactionAsync();
        }

        public async Task CommitAsync()
        {
            if (_currentTransaction == null)
                return;

            try
            {
                await _currentTransaction.CommitAsync();
            }
            finally
            {
                await ClearTransactionAsync();
            }
        }

        public async Task RollbackAsync()
        {
            if (_currentTransaction == null)
                return;

            try
            {
                await _currentTransaction.RollbackAsync();
            }
            finally
            {
                await ClearTransactionAsync();
            }
        }

        public async Task InTransactionAsync(Func<Task> work)
        {
            if (_currentTransaction != null)
            {
                await work();
                return;
            }

            await BeginTransactionAsync();
            try
            {
                await work();
                await CommitAsync();
            }
            catch
            {
                await RollbackAsync();
                throw;
            }
        }

        public async Task<bool> SaveChangesAsync() => await DbContext.SaveChangesAsync() > 0;

        public bool SaveChanges() => DbContext.SaveChanges() > 0;

        public IRepository<TEntity> Repository<TEntity>() where TEntity : class
        {
            if (!_repositories.TryGetValue(typeof(TEntity), out var repository))
            {
                repository = new Repository<TEntity>(this);
                _repositories.Add(typeof(TEntity), repository);
            }

            return (IRepository<TEntity>)repository;
        }

        private async Task ClearTransactionAsync()
        {
            await _currentTransaction!.DisposeAsync();
            _currentTransaction = null;
        }
    }
}
