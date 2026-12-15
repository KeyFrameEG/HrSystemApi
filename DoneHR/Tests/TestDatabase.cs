using System.Globalization;
using BLL.Infrastructure;
using DAL;
using DAL.Entities.Settings;
using DAL.Seeder;
using Helper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Tests
{
    /// <summary>
    /// A new SQL Server database per test run, built by the real migrations (so the scope function is the
    /// real one) and dropped at the end. The server comes from the environment variable DONEHR_TEST_SQL (a
    /// connection string without a database); the database name is always generated here, so a run never
    /// touches an existing database.
    /// </summary>
    public sealed class TestDatabase : IAsyncLifetime
    {
        public const string ServerVariable = "DONEHR_TEST_SQL";

        private readonly ServiceProvider _services;

        public TestDatabase()
        {
            CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-US");
            var server = Environment.GetEnvironmentVariable(ServerVariable)
                ?? throw new InvalidOperationException($"Set {ServerVariable} to a SQL Server connection string without a database.");
            var connection = new SqlConnectionStringBuilder(server) { InitialCatalog = $"DoneHR_Tests_{Guid.NewGuid():N}" };

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddLocalization();
            services.AddHttpContextAccessor();
            services.AddScoped<TestCurrentUser>();
            services.AddScoped<ICurrentUser>(provider => provider.GetRequiredService<TestCurrentUser>());
            services.AddDbContext<Context>(options => options
                .UseSqlServer(connection.ConnectionString)
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking));
            services.AddConventionalServices();
            _services = services.BuildServiceProvider();
        }

        public OrgData Org { get; private set; } = null!;

        /// <summary>A request of the given user: its services see that user as the signed-in one.</summary>
        public AsyncServiceScope Request(TestCurrentUser user)
        {
            var scope = _services.CreateAsyncScope();
            scope.ServiceProvider.GetRequiredService<TestCurrentUser>().CopyFrom(user);
            return scope;
        }

        public async Task InitializeAsync()
        {
            await using var scope = _services.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<Context>();
            await context.Database.MigrateAsync();
            context.HrSettings.AddRange(
                new HrSetting { Key = SettingKeys.EmployeeCodePattern, Value = "EMP-{0000}", EffectiveFrom = DateOnly.MinValue },
                new HrSetting { Key = SettingKeys.HeadcountOverflow, Value = "Warn", EffectiveFrom = DateOnly.MinValue });
            await context.SaveChangesAsync();
            Org = await OrgData.SeedAsync(context);
        }

        public async Task DisposeAsync()
        {
            await using (var scope = _services.CreateAsyncScope())
                await scope.ServiceProvider.GetRequiredService<Context>().Database.EnsureDeletedAsync();
            await _services.DisposeAsync();
        }
    }

    [CollectionDefinition(Name)]
    public sealed class DatabaseCollection : ICollectionFixture<TestDatabase>
    {
        public const string Name = "Database";
    }

    /// <summary>The signed-in user of a test request: a user id, the System Admin flag, and permissions.</summary>
    public sealed class TestCurrentUser : ICurrentUser
    {
        public string? UserId { get; set; }
        public int? SessionId => null;
        public bool IsSystemAdmin { get; set; }
        public HashSet<string> Permissions { get; set; } = [];

        public bool HasAnyPermission(params string[] permissions) => permissions.Any(Permissions.Contains);

        public void CopyFrom(TestCurrentUser other)
        {
            UserId = other.UserId;
            IsSystemAdmin = other.IsSystemAdmin;
            Permissions = [.. other.Permissions];
        }
    }
}
