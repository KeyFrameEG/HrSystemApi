using BLL.Infrastructure.Settings;
using BLL.MangmentOpreation;
using DAL;
using DAL.Entities.Employees;
using DAL.Seeder;
using Helper;
using Helper.Exceptions;
using Helper.Lookups;
using Helper.Resources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace BLL.Infrastructure.Employees
{
    /// <summary>A job change checked against the employee as they are, with the record it adds; nothing is changed yet.</summary>
    public sealed record PreparedJobChange(
        JobChange Change, Employee Employee, EmployeeJobRecord Before, EmployeeJobRecord After,
        ServiceStatus PreviousStatus, ServiceStatus NewStatus, DateOnly? ProbationEndDate, bool OverHeadcount);

    /// <summary>
    /// The rules of a job change and its effect, shared by saving it and by the daily job of scheduled
    /// changes. A change never goes before the employee's latest record or status change: the history
    /// is only added to, never rewritten. Suspend and resume keep the job as it is, so its choices are not checked again.
    /// </summary>
    public interface IJobChangeApplier : IScopedService
    {
        /// <summary>400 on a wrong choice, 409 when the employee's status or the date does not allow it.</summary>
        Task<PreparedJobChange> PrepareAsync(JobChange change);

        /// <summary>Adds the record, closes the one before, and sets the service status; the caller saves.</summary>
        Task ApplyAsync(PreparedJobChange prepared);

        /// <summary>The record the change would add on top of the given one, without any check.</summary>
        Task<EmployeeJobRecord> BuildRecordAsync(JobChange change, EmployeeJobRecord before);

        Task<EmployeeJobRecord> LatestRecordAsync(int employeeId);
    }

    public class JobChangeApplier : IJobChangeApplier
    {
        private static readonly ServiceStatus[] EndedStatuses = [ServiceStatus.Resigned, ServiceStatus.Terminated];

        private readonly IUnitOfWork _uow;
        private readonly IJobRecordRules _jobRules;
        private readonly IHeadcountRule _headcount;
        private readonly IHrSettings _settings;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public JobChangeApplier(IUnitOfWork uow, IJobRecordRules jobRules, IHeadcountRule headcount, IHrSettings settings,
            IStringLocalizer<SharedResource> localizer)
        {
            _uow = uow;
            _jobRules = jobRules;
            _headcount = headcount;
            _settings = settings;
            _localizer = localizer;
        }

        private Context Db => _uow.DbContext;

        public async Task<PreparedJobChange> PrepareAsync(JobChange change)
        {
            var employee = await Db.Employees.AsTracking().FirstAsync(e => e.Id == change.EmployeeId);
            var before = await LatestRecordAsync(change.EmployeeId);
            await RefuseBeforeLatestAsync(change, before);
            var previousStatus = employee.ServiceStatus;
            var newStatus = await NewStatusAsync(change, previousStatus);

            var after = await BuildRecordAsync(change, before);
            if (change.Type is JobChangeType.Transfer or JobChangeType.Promotion && SameJob(before, after))
                throw new InputValidationException(new Dictionary<string, string[]> { ["type"] = [_localizer["JobChangeChangesNothing"]] });
            if (change.Type is not (JobChangeType.Suspend or JobChangeType.Resume))
                await _jobRules.CheckAsync(after);
            await RefuseUnavailableEmploymentTypeAsync(before, after);

            var country = await Db.Locations.Where(l => l.Id == after.LocationId).Select(l => l.Country).FirstAsync();
            var probationEnd = change.Type == JobChangeType.Rehire ? await RehireProbationEndAsync(change, newStatus, country) : employee.ProbationEndDate;
            return new PreparedJobChange(change, employee, before, after, previousStatus, newStatus, probationEnd,
                await OverHeadcountAsync(change, before, after));
        }

        public async Task ApplyAsync(PreparedJobChange prepared)
        {
            var (change, employee, before, after) = (prepared.Change, prepared.Employee, prepared.Before, prepared.After);
            var tracked = await Db.EmployeeJobRecords.AsTracking().FirstAsync(j => j.Id == before.Id);
            if (tracked.EffectiveTo == null || tracked.EffectiveTo >= change.EffectiveDate)
                tracked.EffectiveTo = change.EffectiveDate.AddDays(-1);
            Db.EmployeeJobRecords.Add(after);
            change.JobRecord = after;
            change.Status = JobChangeStatus.Applied;
            change.FailureKey = null;

            if (prepared.NewStatus != prepared.PreviousStatus)
            {
                change.PreviousStatus = prepared.PreviousStatus;
                change.NewStatus = prepared.NewStatus;
                employee.ServiceStatus = prepared.NewStatus;
                Db.EmployeeStatusHistories.Add(new EmployeeStatusHistory
                {
                    EmployeeId = employee.Id, Status = prepared.NewStatus, EffectiveFrom = change.EffectiveDate, Reason = change.Reason,
                });
            }
            if (change.Type == JobChangeType.Rehire)
                await StartNewServiceAsync(employee, change.EffectiveDate, prepared.ProbationEndDate);
        }

        /// <summary>An empty field keeps the value before; a new position brings its grade and a new department its cost center unless chosen.</summary>
        public async Task<EmployeeJobRecord> BuildRecordAsync(JobChange change, EmployeeJobRecord before)
        {
            var positionChanges = change.PositionId != null && change.PositionId != before.PositionId;
            var departmentChanges = change.DepartmentId != null && change.DepartmentId != before.DepartmentId;
            var (managerId, noManagerReason) = change.ManagerEmployeeId != null ? (change.ManagerEmployeeId, null)
                : change.NoManagerReason != null ? ((int?)null, change.NoManagerReason)
                : (before.ManagerEmployeeId, before.NoManagerReason);
            return new EmployeeJobRecord
            {
                EmployeeId = before.EmployeeId,
                CompanyId = change.CompanyId ?? before.CompanyId,
                LocationId = change.LocationId ?? before.LocationId,
                DepartmentId = change.DepartmentId ?? before.DepartmentId,
                PositionId = change.PositionId ?? before.PositionId,
                GradeId = change.GradeId
                    ?? (positionChanges ? await Db.Positions.Where(p => p.Id == change.PositionId).Select(p => p.GradeId).FirstOrDefaultAsync() : before.GradeId),
                CostCenterId = change.CostCenterId
                    ?? (departmentChanges ? await Db.Departments.Where(d => d.Id == change.DepartmentId).Select(d => d.CostCenterId).FirstOrDefaultAsync() : before.CostCenterId),
                EmploymentTypeId = change.EmploymentTypeId ?? before.EmploymentTypeId,
                ManagerEmployeeId = managerId,
                NoManagerReason = noManagerReason,
                EffectiveFrom = change.EffectiveDate,
                ChangeType = change.Type,
                Reason = change.Reason,
            };
        }

        public Task<EmployeeJobRecord> LatestRecordAsync(int employeeId) =>
            Db.EmployeeJobRecords.Where(j => j.EmployeeId == employeeId)
                .OrderByDescending(j => j.EffectiveFrom).ThenByDescending(j => j.Id).FirstAsync();

        private async Task RefuseBeforeLatestAsync(JobChange change, EmployeeJobRecord latest)
        {
            var latestStatus = await Db.EmployeeStatusHistories.Where(s => s.EmployeeId == change.EmployeeId)
                .MaxAsync(s => (DateOnly?)s.EffectiveFrom);
            var latestDate = latestStatus > latest.EffectiveFrom ? latestStatus.Value : latest.EffectiveFrom;
            if (change.EffectiveDate < latestDate)
                throw new ConflictException("JobChangeBeforeLatest", new { latestDate });
        }

        /// <summary>Transfers and promotions keep the status; a suspension needs an employee in service, a resumption a suspended one, a rehire one whose service ended.</summary>
        private async Task<ServiceStatus> NewStatusAsync(JobChange change, ServiceStatus current)
        {
            switch (change.Type)
            {
                case JobChangeType.Rehire:
                    return EndedStatuses.Contains(current) ? change.NewStatus!.Value : throw new ConflictException("RehireOnlyEndedService");
                case JobChangeType.Resume:
                    return current == ServiceStatus.Suspended ? await StatusBeforeSuspensionAsync(change.EmployeeId) : throw new ConflictException("ResumeOnlySuspended");
                case JobChangeType.Suspend when current == ServiceStatus.Suspended:
                    throw new ConflictException("EmployeeAlreadySuspended");
            }
            if (!ServiceStatuses.InService.Contains(current))
                throw new ConflictException("JobChangeNotInService");
            return change.Type == JobChangeType.Suspend ? ServiceStatus.Suspended : current;
        }

        private async Task<ServiceStatus> StatusBeforeSuspensionAsync(int employeeId) =>
            await Db.EmployeeStatusHistories.Where(s => s.EmployeeId == employeeId && s.Status != ServiceStatus.Suspended)
                .OrderByDescending(s => s.EffectiveFrom).ThenByDescending(s => s.Id).Select(s => (ServiceStatus?)s.Status).FirstOrDefaultAsync()
            ?? ServiceStatus.Active;

        private static bool SameJob(EmployeeJobRecord before, EmployeeJobRecord after) =>
            before.CompanyId == after.CompanyId && before.LocationId == after.LocationId && before.DepartmentId == after.DepartmentId
            && before.PositionId == after.PositionId && before.GradeId == after.GradeId && before.CostCenterId == after.CostCenterId
            && before.EmploymentTypeId == after.EmploymentTypeId && before.ManagerEmployeeId == after.ManagerEmployeeId
            && before.NoManagerReason == after.NoManagerReason;

        /// <summary>The employment type must exist in the country of the new branch, as when hiring.</summary>
        private async Task RefuseUnavailableEmploymentTypeAsync(EmployeeJobRecord before, EmployeeJobRecord after)
        {
            if (after.EmploymentTypeId is not int typeId || (after.LocationId == before.LocationId && after.EmploymentTypeId == before.EmploymentTypeId))
                return;
            var country = await Db.Locations.Where(l => l.Id == after.LocationId).Select(l => l.Country).FirstOrDefaultAsync();
            if (!await Db.IsAvailableAsync(typeId, LookupCategoryKeys.EmploymentType, country))
                throw new InputValidationException(new Dictionary<string, string[]> { ["employmentTypeId"] = [_localizer["EmploymentTypeNotAvailable"]] });
        }

        private async Task<DateOnly?> RehireProbationEndAsync(JobChange change, ServiceStatus newStatus, string country)
        {
            if (change.ProbationEndDate != null || newStatus == ServiceStatus.Active)
                return change.ProbationEndDate;
            var days = int.Parse(await _settings.GetForCountryAsync(SettingKeys.ProbationDays, country));
            return change.EffectiveDate.AddDays(days);
        }

        /// <summary>A rehire and a move to another position take a place of the position on the date (Org.HeadcountOverflow).</summary>
        private async Task<bool> OverHeadcountAsync(JobChange change, EmployeeJobRecord before, EmployeeJobRecord after)
        {
            if (change.Type != JobChangeType.Rehire && after.PositionId == before.PositionId)
                return false;
            var holders = await Db.EmployeeJobRecords.InForce(change.EffectiveDate)
                .CountAsync(j => j.PositionId == after.PositionId && j.EmployeeId != change.EmployeeId);
            var approved = await Db.Positions.Where(p => p.Id == after.PositionId).Select(p => p.ApprovedHeadcount).FirstAsync();
            return await _headcount.CheckAsync(holders + 1, approved);
        }

        /// <summary>A new service period: the hire date and probation of this period, and the account opened again.</summary>
        private async Task StartNewServiceAsync(Employee employee, DateOnly hireDate, DateOnly? probationEnd)
        {
            employee.HireDate = hireDate;
            employee.ProbationEndDate = probationEnd;
            var account = await Db.Users.AsTracking().FirstOrDefaultAsync(u => u.EmployeeId == employee.Id && !u.IsActive);
            if (account != null)
                account.IsActive = true;
        }
    }
}
