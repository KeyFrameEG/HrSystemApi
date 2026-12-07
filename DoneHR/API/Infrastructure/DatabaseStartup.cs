using DAL;
using DAL.Seeder;
using Microsoft.EntityFrameworkCore;

namespace API.Infrastructure
{
    /// <summary>
    /// On every start, before any request: applies the pending migrations (pattern of Done's
    /// ApplyPendingMigrations), then runs the seeder. A failure stops the start. EF Core takes a
    /// database lock (sp_getapplock) while it migrates, so two instances starting together do not
    /// migrate at once.
    /// </summary>
    public static class DatabaseStartup
    {
        public static async Task MigrateAndSeedAsync(this WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var services = scope.ServiceProvider;
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DatabaseStartup));
            var context = services.GetRequiredService<Context>();

            try
            {
                var pending = (await context.Database.GetPendingMigrationsAsync()).ToList();
                if (pending.Count == 0)
                {
                    logger.LogInformation("No pending migrations.");
                }
                else
                {
                    logger.LogInformation("Applying {Count} pending migration(s): {Migrations}", pending.Count, string.Join(", ", pending));
                    await context.Database.MigrateAsync();
                    logger.LogInformation("Migrations applied.");
                }

                await services.GetRequiredService<DatabaseSeeder>().SeedAsync();
            }
            catch (Exception exception)
            {
                logger.LogCritical(exception, "Database migration or seeding failed. The API did not start.");
                throw;
            }
        }
    }
}
