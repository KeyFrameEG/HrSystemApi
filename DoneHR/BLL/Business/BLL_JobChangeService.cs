using BLL.Infrastructure.Employees;
using BLL.Infrastructure.Organization;
using BLL.Infrastructure.Settings;
using BLL.MangmentOpreation;
using BLL.Services;
using BLL.ViewModels.Employees;
using DAL;
using DAL.Entities.Employees;
using Helper.Exceptions;
using Helper.Resources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace BLL.Business
{
    /// <summary>
    /// Job changes (screen ش05, HrEmployee.JobChange): the before and after, then saving. A change dated today
    /// or before is added to the history at once; a later one waits as scheduled for the daily job
    /// (ApplyScheduledJobChanges) and can be cancelled until then. A backdated change, or a second change on
    /// the same day, is saved only when the user confirms it with a reason.
    /// </summary>
    public class BLL_JobChangeService : IJobChangeService
    {
        private const string SameDay = "SameDay";
        private const string Backdated = "Backdated";

        private readonly IUnitOfWork _uow;
        private readonly IEmployeeScope _scope;
        private readonly IJobChangeApplier _applier;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public BLL_JobChangeService(IUnitOfWork uow, IEmployeeScope scope, IJobChangeApplier applier, IStringLocalizer<SharedResource> localizer)
        {
            _uow = uow;
            _scope = scope;
            _applier = applier;
            _localizer = localizer;
        }

        private Context Db => _uow.DbContext;

        public async Task<JobChangePreviewVM> PreviewAsync(JobChangeVM model)
        {
            await RequireInScopeAsync(model.EmployeeId);
            var prepared = await _applier.PrepareAsync(ToChange(model));
            var (change, employee) = (prepared.Change, prepared.Employee);
            var before = await Db.EmployeeJobRecords.Where(j => j.Id == prepared.Before.Id).Select(JobCards.Card).SingleAsync();
            var hireDate = change.Type == JobChangeType.Rehire ? change.EffectiveDate : employee.HireDate;
            var after = await Db.DescribeAsync(prepared.After, hireDate, prepared.ProbationEndDate);

            var changes = JobCards.Changes(before, after);
            if (prepared.NewStatus != prepared.PreviousStatus)
                changes.Add(JobCards.StatusChange(prepared.PreviousStatus, prepared.NewStatus));
            return new JobChangePreviewVM
            {
                Employee = new NamedRefVM { Id = employee.Id, Code = employee.Code, NameAr = employee.NameAr, NameEn = employee.NameEn },
                Type = change.Type.ToString(),
                EffectiveDate = change.EffectiveDate,
                Scheduled = change.EffectiveDate > HrSettings.Today,
                Before = before,
                After = after,
                ServiceStatusBefore = prepared.PreviousStatus.ToString(),
                ServiceStatusAfter = prepared.NewStatus.ToString(),
                Changes = changes,
                CountryChange = before.Location.Country == after.Location.Country ? null
                    : new CountryChangeVM { From = before.Location.Country, To = after.Location.Country },
                OverHeadcount = prepared.OverHeadcount,
                NeedsConfirmation = await ConfirmationsAsync(prepared),
                ScheduledChanges = await ScheduledOfAsync(employee.Id),
            };
        }

        public async Task<JobChangeSavedVM> SaveAsync(JobChangeVM model)
        {
            await RequireInScopeAsync(model.EmployeeId);
            var change = ToChange(model);
            var prepared = await _applier.PrepareAsync(change);
            var confirmations = await ConfirmationsAsync(prepared);
            if (confirmations.Count > 0)
            {
                if (string.IsNullOrWhiteSpace(model.OverrideReason))
                    throw new ConflictException(confirmations.Contains(SameDay) ? "JobChangeSameDay" : "JobChangeBackdated", new { needsConfirmation = confirmations });
                change.OverrideReason = model.OverrideReason.Trim();
            }

            if (change.EffectiveDate <= HrSettings.Today)
                await _applier.ApplyAsync(prepared);
            else
                change.Status = JobChangeStatus.Scheduled;
            Db.JobChanges.Add(change);
            await _uow.SaveChangesAsync();
            return new JobChangeSavedVM
            {
                Id = change.Id,
                Status = change.Status.ToString(),
                EffectiveDate = change.EffectiveDate,
                OverHeadcount = prepared.OverHeadcount,
            };
        }

        public async Task<List<ScheduledJobChangeVM>> GetScheduledAsync(GetScheduledChangesVM model)
        {
            var inScope = _scope.Employees().Select(e => e.Id);
            var changes = await Db.JobChanges
                .Where(c => (c.Status == JobChangeStatus.Scheduled || c.Status == JobChangeStatus.Failed) && inScope.Contains(c.EmployeeId)
                    && (model.EmployeeId == null || c.EmployeeId == model.EmployeeId))
                .Include(c => c.Employee)
                .OrderBy(c => c.EffectiveDate).ThenBy(c => c.Id)
                .ToListAsync();
            var authors = await Db.AuthorsAsync(changes.Select(c => c.CreatedBy));
            var scheduled = new List<ScheduledJobChangeVM>();
            foreach (var change in changes)
                scheduled.Add(await ToScheduledAsync(change, change.CreatedBy == null ? null : authors.GetValueOrDefault(change.CreatedBy)));
            return scheduled;
        }

        public async Task CancelAsync(JobChangeIdVM model)
        {
            var change = await Db.JobChanges.AsTracking().FirstOrDefaultAsync(c => c.Id == model.Id);
            if (change == null || !await _scope.CanViewAsync(change.EmployeeId))
                throw new NotFoundException();
            if (change.Status is not (JobChangeStatus.Scheduled or JobChangeStatus.Failed))
                throw new ConflictException("JobChangeNotScheduled");
            change.Status = JobChangeStatus.Cancelled;
            await _uow.SaveChangesAsync();
        }

        private async Task<ScheduledJobChangeVM> ToScheduledAsync(JobChange change, NamedRefVM? author) => new()
        {
            Id = change.Id,
            Employee = new NamedRefVM { Id = change.EmployeeId, Code = change.Employee.Code, NameAr = change.Employee.NameAr, NameEn = change.Employee.NameEn },
            Type = change.Type.ToString(),
            EffectiveDate = change.EffectiveDate,
            Reason = change.Reason,
            Status = change.Status.ToString(),
            Failure = change.FailureKey == null ? null : _localizer[change.FailureKey].Value,
            CreatedByNameAr = author?.NameAr,
            CreatedByNameEn = author?.NameEn,
            CreatedAt = change.CreatedAt,
            Changes = await Db.PendingChangesAsync(_applier, change),
        };

        private Task<List<JobChangeRefVM>> ScheduledOfAsync(int employeeId) =>
            Db.JobChanges.Where(c => c.EmployeeId == employeeId && c.Status == JobChangeStatus.Scheduled)
                .OrderBy(c => c.EffectiveDate)
                .Select(c => new JobChangeRefVM { Id = c.Id, Type = c.Type.ToString(), EffectiveDate = c.EffectiveDate })
                .ToListAsync();

        private async Task RequireInScopeAsync(int employeeId)
        {
            if (!await _scope.CanViewAsync(employeeId))
                throw new NotFoundException();
        }

        /// <summary>SameDay: the latest record or a scheduled change starts on the date; Backdated: the date is before today.</summary>
        private async Task<List<string>> ConfirmationsAsync(PreparedJobChange prepared)
        {
            var change = prepared.Change;
            var confirmations = new List<string>();
            if (prepared.Before.EffectiveFrom == change.EffectiveDate
                || await Db.JobChanges.AnyAsync(c => c.EmployeeId == change.EmployeeId && c.Status == JobChangeStatus.Scheduled && c.EffectiveDate == change.EffectiveDate))
                confirmations.Add(SameDay);
            if (change.EffectiveDate < HrSettings.Today)
                confirmations.Add(Backdated);
            return confirmations;
        }

        private static JobChange ToChange(JobChangeVM model) => new()
        {
            EmployeeId = model.EmployeeId,
            Type = Enum.Parse<JobChangeType>(model.Type),
            EffectiveDate = model.EffectiveDate,
            Reason = model.Reason.Trim(),
            CompanyId = model.CompanyId,
            LocationId = model.LocationId,
            DepartmentId = model.DepartmentId,
            PositionId = model.PositionId,
            GradeId = model.GradeId,
            CostCenterId = model.CostCenterId,
            EmploymentTypeId = model.EmploymentTypeId,
            ManagerEmployeeId = model.ManagerEmployeeId,
            NoManagerReason = OrgNames.TrimToNull(model.NoManagerReason),
            NewStatus = model.StartStatus == null ? null : Enum.Parse<ServiceStatus>(model.StartStatus),
            ProbationEndDate = model.ProbationEndDate,
        };
    }
}
