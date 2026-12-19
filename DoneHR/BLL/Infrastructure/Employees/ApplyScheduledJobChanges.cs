using BLL.Infrastructure.Jobs;
using BLL.Infrastructure.Settings;
using BLL.MangmentOpreation;
using DAL.Entities.Employees;
using Helper.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BLL.Infrastructure.Employees
{
    /// <summary>
    /// Applies every scheduled job change whose date has come, oldest first, each saved on its own. A change
    /// whose data no longer holds (a position closed, the employee's status changed) is marked Failed with the
    /// reason, for HR to cancel and save again; the others still apply. A missed day is caught up on the next run.
    /// </summary>
    public class ApplyScheduledJobChanges : IRecurringJob
    {
        private readonly IUnitOfWork _uow;
        private readonly IJobChangeApplier _applier;

        public ApplyScheduledJobChanges(IUnitOfWork uow, IJobChangeApplier applier)
        {
            _uow = uow;
            _applier = applier;
        }

        public string Id => "Employees.ApplyScheduledJobChanges";

        public string Cron => "5 0 * * *";

        public int Phase => 3;

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            var due = await _uow.DbContext.JobChanges.AsTracking()
                .Where(c => c.Status == JobChangeStatus.Scheduled && c.EffectiveDate <= HrSettings.Today)
                .OrderBy(c => c.EffectiveDate).ThenBy(c => c.Id)
                .ToListAsync(cancellationToken);
            foreach (var change in due)
            {
                try
                {
                    await _applier.ApplyAsync(await _applier.PrepareAsync(change));
                }
                catch (ConflictException refusal)
                {
                    Fail(change, refusal.MessageKey!);
                }
                catch (InputValidationException)
                {
                    Fail(change, "JobChangeDataNotAvailable");
                }
                await _uow.SaveChangesAsync();
            }
        }

        private static void Fail(JobChange change, string reasonKey)
        {
            change.Status = JobChangeStatus.Failed;
            change.FailureKey = reasonKey;
        }
    }
}
