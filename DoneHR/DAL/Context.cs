using System.Linq.Expressions;
using DAL.Entities;
using DAL.Entities.Files;
using DAL.Entities.Identity;
using DAL.Entities.Lookups;
using DAL.Entities.Notifications;
using Helper;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DAL
{
    public class Context : IdentityDbContext<ApplicationUser, ApplicationRole, string>
    {
        private const int UserIdMaxLength = 450;
        private const int SystemKeyMaxLength = 100;

        private readonly ICurrentUser _currentUser;

        public Context(DbContextOptions<Context> options, ICurrentUser currentUser)
            : base(options)
        {
            _currentUser = currentUser;
        }

        public DbSet<UserSession> UserSessions => Set<UserSession>();
        public DbSet<PermissionDefinition> PermissionDefinitions => Set<PermissionDefinition>();
        public DbSet<LookupCategory> LookupCategories => Set<LookupCategory>();
        public DbSet<Lookup> Lookups => Set<Lookup>();
        public DbSet<StoredFile> StoredFiles => Set<StoredFile>();
        public DbSet<Notification> Notifications => Set<Notification>();
        public DbSet<NotificationSetting> NotificationSettings => Set<NotificationSetting>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(Context).Assembly);
            ConfigureBaseEntities(modelBuilder);
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            FillAuditFields();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            FillAuditFields();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        /// <summary>
        /// Column sizes of the base fields, and the IsDeleted query filter, on every root entity
        /// that inherits BaseEntity. A derived type in a hierarchy shares its root's columns and filter.
        /// </summary>
        private static void ConfigureBaseEntities(ModelBuilder modelBuilder)
        {
            var rootEntityTypes = modelBuilder.Model.GetEntityTypes()
                .Where(t => t.BaseType == null && typeof(BaseEntity).IsAssignableFrom(t.ClrType))
                .ToList();

            foreach (var entityType in rootEntityTypes)
            {
                var entity = modelBuilder.Entity(entityType.ClrType);
                entity.Property(nameof(BaseEntity.CreatedBy)).HasMaxLength(UserIdMaxLength);
                entity.Property(nameof(BaseEntity.UpdatedBy)).HasMaxLength(UserIdMaxLength);
                entity.Property(nameof(BaseEntity.SystemKey)).HasMaxLength(SystemKeyMaxLength);

                var parameter = Expression.Parameter(entityType.ClrType, "e");
                var notDeleted = Expression.Lambda(
                    Expression.Not(Expression.Property(parameter, nameof(BaseEntity.IsDeleted))),
                    parameter);
                entity.HasQueryFilter(notDeleted);
            }
        }

        private void FillAuditFields()
        {
            var now = DateTime.UtcNow;
            var userId = _currentUser.UserId;

            foreach (var entry in ChangeTracker.Entries<BaseEntity>())
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        entry.Entity.CreatedAt = now;
                        entry.Entity.CreatedBy = userId;
                        break;
                    case EntityState.Modified:
                        entry.Entity.UpdatedAt = now;
                        entry.Entity.UpdatedBy = userId;
                        entry.Property(e => e.CreatedAt).IsModified = false;
                        entry.Property(e => e.CreatedBy).IsModified = false;
                        break;
                }
            }
        }
    }
}
