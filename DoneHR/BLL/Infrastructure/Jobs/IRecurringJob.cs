using Helper;

namespace BLL.Infrastructure.Jobs
{
    /// <summary>
    /// A job a part runs on a schedule (accrual, alerts, escalation, last-day deactivation). A class that
    /// implements it in the BLL is registered by convention; at start the API schedules every one in
    /// Hangfire under its Id and removes schedules whose job no longer exists. It runs with no signed-in
    /// user, so its changes are audited as the system's, and it does not run while its phase is off.
    /// </summary>
    public interface IRecurringJob : IScopedService
    {
        /// <summary>Stable and unique, such as "Leave.MonthlyAccrual".</summary>
        string Id { get; }

        /// <summary>A cron expression in UTC, such as "0 2 * * *" (every day at 02:00).</summary>
        string Cron { get; }

        int Phase { get; }

        Task RunAsync(CancellationToken cancellationToken);
    }
}
