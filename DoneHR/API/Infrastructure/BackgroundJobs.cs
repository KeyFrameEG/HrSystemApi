using API.Services;
using BLL.Infrastructure.Jobs;
using BLL.Infrastructure.Settings;
using Hangfire;
using Hangfire.SqlServer;
using Hangfire.Storage;

namespace API.Infrastructure
{
    /// <summary>
    /// Hangfire with its tables in the HR database (its own "HangFire" schema, created by Hangfire), a
    /// server in the API process, the dashboard for System Admins, and the parts' recurring jobs.
    /// </summary>
    public static class BackgroundJobs
    {
        public static IServiceCollection AddBackgroundJobs(this IServiceCollection services, string connectionString)
        {
            services.AddHangfire(config => config
                .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
                .UseSimpleAssemblyNameTypeSerializer()
                .UseRecommendedSerializerSettings()
                .UseSqlServerStorage(connectionString, new SqlServerStorageOptions { PrepareSchemaIfNecessary = true }));
            services.AddHangfireServer();
            services.AddScoped<RecurringJobRunner>();
            return services;
        }

        /// <summary>The dashboard is on in Development, and elsewhere only when "Hangfire:DashboardEnabled" is true.</summary>
        public static void UseBackgroundJobs(this WebApplication app)
        {
            if (app.Configuration.GetValue<bool?>("Hangfire:DashboardEnabled") ?? app.Environment.IsDevelopment())
            {
                app.UseHangfireDashboard(HangfireAuthorizationFilter.Path, new DashboardOptions
                {
                    Authorization = [new HangfireAuthorizationFilter()],
                    DashboardTitle = "DoneHR jobs",
                });
            }

            ScheduleRecurringJobs(app);
        }

        private static void ScheduleRecurringJobs(WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var jobs = scope.ServiceProvider.GetServices<IRecurringJob>().ToList();
            var manager = scope.ServiceProvider.GetRequiredService<IRecurringJobManager>();
            foreach (var job in jobs)
            {
                var id = job.Id;
                manager.AddOrUpdate<RecurringJobRunner>(id, runner => runner.RunAsync(id, CancellationToken.None), job.Cron,
                    new RecurringJobOptions { TimeZone = TimeZoneInfo.Utc });
            }

            using var connection = JobStorage.Current.GetConnection();
            foreach (var stale in connection.GetRecurringJobs().Where(r => jobs.All(job => job.Id != r.Id)))
                manager.RemoveIfExists(stale.Id);
        }
    }

    /// <summary>What Hangfire calls: finds the job by id in a fresh scope and runs it unless its phase is off.</summary>
    public class RecurringJobRunner
    {
        private readonly IEnumerable<IRecurringJob> _jobs;
        private readonly IHrSettings _settings;
        private readonly ILogger<RecurringJobRunner> _logger;

        public RecurringJobRunner(IEnumerable<IRecurringJob> jobs, IHrSettings settings, ILogger<RecurringJobRunner> logger)
        {
            _jobs = jobs;
            _settings = settings;
            _logger = logger;
        }

        public async Task RunAsync(string id, CancellationToken cancellationToken)
        {
            var job = _jobs.Single(j => j.Id == id);
            if (!await _settings.IsPhaseEnabledAsync(job.Phase))
            {
                _logger.LogInformation("Job {JobId} skipped: phase {Phase} is off.", id, job.Phase);
                return;
            }

            await job.RunAsync(cancellationToken);
        }
    }
}
