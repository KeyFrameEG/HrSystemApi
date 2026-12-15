using BLL.MangmentOpreation;
using DAL.Entities.Employees;
using Helper;
using Helper.Exceptions;
using Helper.Resources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace BLL.Infrastructure.Employees
{
    /// <summary>
    /// The choices of a new job record: an active company, and an active department, branch, position,
    /// grade, and cost center of that company (the position of that department), and a line manager in
    /// service other than the employee. Job records are never edited, so every choice is checked.
    /// </summary>
    public interface IJobRecordRules : IScopedService
    {
        /// <summary>400 on the field of each wrong choice, all at once.</summary>
        Task CheckAsync(EmployeeJobRecord record);
    }

    public class JobRecordRules : IJobRecordRules
    {
        private readonly IUnitOfWork _uow;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public JobRecordRules(IUnitOfWork uow, IStringLocalizer<SharedResource> localizer)
        {
            _uow = uow;
            _localizer = localizer;
        }

        public async Task CheckAsync(EmployeeJobRecord record)
        {
            var errors = new Dictionary<string, string[]>();
            void Refuse(string field, string messageKey) => errors[field] = [_localizer[messageKey]];

            var context = _uow.DbContext;
            if (!await context.Companies.AnyAsync(c => c.Id == record.CompanyId && c.IsActive))
                Refuse("companyId", "CompanyNotAvailable");

            var department = await context.Departments.Where(d => d.Id == record.DepartmentId && d.IsActive)
                .Select(d => new { d.Sector.CompanyId }).FirstOrDefaultAsync();
            if (department == null)
                Refuse("departmentId", "DepartmentNotAvailable");
            else if (department.CompanyId != record.CompanyId)
                Refuse("departmentId", "JobDepartmentOtherCompany");

            var location = await context.Locations.Where(l => l.Id == record.LocationId && l.IsActive)
                .Select(l => new { l.CompanyId }).FirstOrDefaultAsync();
            if (location == null)
                Refuse("locationId", "LocationNotAvailable");
            else if (location.CompanyId != record.CompanyId)
                Refuse("locationId", "JobLocationOtherCompany");

            var position = await context.Positions.Where(p => p.Id == record.PositionId && p.IsActive)
                .Select(p => new { p.DepartmentId }).FirstOrDefaultAsync();
            if (position == null)
                Refuse("positionId", "PositionNotAvailable");
            else if (position.DepartmentId != record.DepartmentId)
                Refuse("positionId", "JobPositionOtherDepartment");

            if (!await context.Grades.AnyAsync(g => g.Id == record.GradeId && g.IsActive))
                Refuse("gradeId", "GradeNotAvailable");

            await CheckOptionalAsync(record, Refuse);
            if (errors.Count > 0)
                throw new InputValidationException(errors);
        }

        private async Task CheckOptionalAsync(EmployeeJobRecord record, Action<string, string> refuse)
        {
            var context = _uow.DbContext;
            if (record.CostCenterId != null)
            {
                var costCenter = await context.CostCenters.Where(c => c.Id == record.CostCenterId && c.IsActive)
                    .Select(c => new { c.CompanyId }).FirstOrDefaultAsync();
                if (costCenter == null)
                    refuse("costCenterId", "CostCenterNotAvailable");
                else if (costCenter.CompanyId != record.CompanyId)
                    refuse("costCenterId", "JobCostCenterOtherCompany");
            }

            if (record.ManagerEmployeeId != null && (record.ManagerEmployeeId == record.EmployeeId
                || !await context.Employees.AnyAsync(e => e.Id == record.ManagerEmployeeId && ServiceStatuses.InService.Contains(e.ServiceStatus))))
                refuse("managerEmployeeId", "ManagerNotAvailable");
        }
    }
}
