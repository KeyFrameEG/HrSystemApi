using System.Linq.Expressions;
using System.Reflection;
using DAL.Audit;
using DAL.Config.Employees;
using DAL.Entities;
using DAL.Entities.Audit;
using DAL.Entities.Employees;
using DAL.Entities.Files;
using DAL.Entities.Identity;
using DAL.Entities.Lookups;
using DAL.Entities.Notifications;
using DAL.Entities.Organization;
using DAL.Entities.Settings;
using DAL.Security;
using Helper;
using Helper.Text;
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
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
        public DbSet<SensitiveViewLog> SensitiveViewLogs => Set<SensitiveViewLog>();
        public DbSet<HrSetting> HrSettings => Set<HrSetting>();
        public DbSet<Company> Companies => Set<Company>();
        public DbSet<Sector> Sectors => Set<Sector>();
        public DbSet<Department> Departments => Set<Department>();
        public DbSet<CostCenter> CostCenters => Set<CostCenter>();
        public DbSet<Grade> Grades => Set<Grade>();
        public DbSet<Position> Positions => Set<Position>();
        public DbSet<Location> Locations => Set<Location>();
        public DbSet<Employee> Employees => Set<Employee>();
        public DbSet<EmployeeJobRecord> EmployeeJobRecords => Set<EmployeeJobRecord>();
        public DbSet<EmployeeStatusHistory> EmployeeStatusHistories => Set<EmployeeStatusHistory>();
        public DbSet<EmployeeContract> EmployeeContracts => Set<EmployeeContract>();
        public DbSet<EmployeeDraft> EmployeeDrafts => Set<EmployeeDraft>();
        public DbSet<EmergencyContact> EmergencyContacts => Set<EmergencyContact>();
        public DbSet<EmployeeDependent> EmployeeDependents => Set<EmployeeDependent>();
        public DbSet<EmployeeEducation> EmployeeEducations => Set<EmployeeEducation>();
        public DbSet<EmployeeExperience> EmployeeExperiences => Set<EmployeeExperience>();
        public DbSet<EmployeeBankAccount> EmployeeBankAccounts => Set<EmployeeBankAccount>();
        public DbSet<EmployeeDocument> EmployeeDocuments => Set<EmployeeDocument>();
        public DbSet<JobChange> JobChanges => Set<JobChange>();
        public DbSet<ImportBatch> ImportBatches => Set<ImportBatch>();
        public DbSet<ImportRow> ImportRows => Set<ImportRow>();
        public DbSet<LetterTemplate> LetterTemplates => Set<LetterTemplate>();
        public DbSet<IssuedLetter> IssuedLetters => Set<IssuedLetter>();
        public DbSet<Asset> Assets => Set<Asset>();
        public DbSet<AssetAssignment> AssetAssignments => Set<AssetAssignment>();
        public DbSet<OnboardingTemplateItem> OnboardingTemplateItems => Set<OnboardingTemplateItem>();
        public DbSet<OnboardingChecklist> OnboardingChecklists => Set<OnboardingChecklist>();
        public DbSet<OnboardingItem> OnboardingItems => Set<OnboardingItem>();

        /// <summary>
        /// The employees a user sees by relationship on a day (plan section 4.3): their own file, everyone
        /// under them in the reporting chain, everyone in the departments they head and their sub-departments,
        /// and everyone in the sector they head. The database function is created by the migration P3A1_Employees.
        /// </summary>
        public IQueryable<ScopedEmployee> ScopedEmployeeIds(string userId, DateOnly day) =>
            FromExpression(() => ScopedEmployeeIds(userId, day));

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(Context).Assembly);
            modelBuilder.HasDbFunction(typeof(Context).GetMethod(nameof(ScopedEmployeeIds))!);
            modelBuilder.HasSequence<int>(EmployeeConfig.CodeSequence);
            ConfigureBaseEntities(modelBuilder);
            ConfigureEncryptedColumns(modelBuilder);
        }

        /// <summary>
        /// Saves the changes and their AuditLog rows in one transaction: the caller's, or one of its own.
        /// The rows are added after the first save because an added record gets its key only then.
        /// </summary>
        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            EnsureAccepting(acceptAllChangesOnSuccess);
            FillSearchNames();
            FillAuditFields();
            var pending = AuditTrail.Capture(ChangeTracker);
            if (pending.Count == 0)
                return base.SaveChanges(acceptAllChangesOnSuccess);

            using var ownTransaction = Database.CurrentTransaction == null ? Database.BeginTransaction() : null;
            var saved = base.SaveChanges(acceptAllChangesOnSuccess);
            AddAuditLogs(pending);
            base.SaveChanges(acceptAllChangesOnSuccess);
            ownTransaction?.Commit();
            return saved;
        }

        public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            EnsureAccepting(acceptAllChangesOnSuccess);
            FillSearchNames();
            FillAuditFields();
            var pending = await AuditTrail.CaptureAsync(ChangeTracker, cancellationToken);
            if (pending.Count == 0)
                return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);

            await using var ownTransaction = Database.CurrentTransaction == null ? await Database.BeginTransactionAsync(cancellationToken) : null;
            var saved = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
            AddAuditLogs(pending);
            await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
            if (ownTransaction != null)
                await ownTransaction.CommitAsync(cancellationToken);
            return saved;
        }

        /// <summary>The second save (the audit rows) would save the first changes again if they were not accepted.</summary>
        private static void EnsureAccepting(bool acceptAllChangesOnSuccess)
        {
            if (!acceptAllChangesOnSuccess)
                throw new NotSupportedException("Saving without accepting the changes is not supported: the audit log is written by a second save.");
        }

        private void AddAuditLogs(List<AuditTrail.PendingEntry> pending)
        {
            AuditLogs.AddRange(pending.Select(entry => entry.ToLog()));
            FillAuditFields();
        }

        private static void ConfigureEncryptedColumns(ModelBuilder modelBuilder)
        {
            var encrypted = modelBuilder.Model.GetEntityTypes()
                .SelectMany(t => t.GetProperties())
                .Where(p => p.PropertyInfo?.GetCustomAttribute<EncryptedAttribute>() != null);

            foreach (var property in encrypted)
            {
                property.SetValueConverter(ColumnEncryption.ConverterFor(property.ClrType)
                    ?? throw new InvalidOperationException($"{property.DeclaringType.DisplayName()}.{property.Name}: only text and decimal columns can be encrypted."));
                property.SetMaxLength(null);
            }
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

        private void FillSearchNames()
        {
            foreach (var entry in ChangeTracker.Entries<ISearchableNames>())
            {
                if (entry.State is EntityState.Added or EntityState.Modified)
                    entry.Entity.SearchName = SearchText.ForNames(entry.Entity.NameAr, entry.Entity.NameEn);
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
