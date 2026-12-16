using BLL.Infrastructure.Settings;
using DAL;
using DAL.Entities.Employees;
using Helper.Text;
using Microsoft.EntityFrameworkCore;

namespace BLL.Infrastructure.Employees
{
    /// <summary>The shared reads of job data, so every count and rule agrees on "in force" and "in service".</summary>
    public static class EmployeeQueries
    {
        /// <summary>The job records in force on a day, of employees in service (ServiceStatuses.InService).</summary>
        public static IQueryable<EmployeeJobRecord> InForce(this IQueryable<EmployeeJobRecord> records, DateOnly day) =>
            records.Where(j => j.EffectiveFrom <= day && (j.EffectiveTo == null || j.EffectiveTo >= day)
                && ServiceStatuses.InService.Contains(j.Employee.ServiceStatus));

        /// <summary>
        /// The one job record that describes each employee on a day, whatever their status: the latest record
        /// started on or before the day (the last one of an employee whose service ended), or the first one of
        /// an employee whose hire is still ahead. Lists that show employees of any status read it.
        /// </summary>
        public static IQueryable<EmployeeJobRecord> Current(this IQueryable<EmployeeJobRecord> records, Context context, DateOnly day) =>
            records.Where(j => j.Id == context.EmployeeJobRecords
                .Where(x => x.EmployeeId == j.EmployeeId)
                .OrderBy(x => x.EffectiveFrom > day)
                .ThenByDescending(x => x.EffectiveFrom > day ? DateOnly.MinValue : x.EffectiveFrom)
                .ThenBy(x => x.EffectiveFrom)
                .ThenByDescending(x => x.Id)
                .Select(x => x.Id)
                .FirstOrDefault());

        /// <summary>Records of employees whose name (Arabic spelling ignored, plan section 5.3) or code holds the text; empty text keeps all.</summary>
        public static IQueryable<EmployeeJobRecord> MatchingSearch(this IQueryable<EmployeeJobRecord> records, string? search)
        {
            search = search?.Trim();
            if (string.IsNullOrEmpty(search))
                return records;
            var searchName = SearchText.Normalize(search);
            return records.Where(j => j.Employee.SearchName.Contains(searchName) || j.Employee.Code.Contains(search));
        }

        /// <summary>A sector manager or department head is an employee in service working for the record's company today.</summary>
        public static Task<bool> CanHeadAsync(this Context context, int employeeId, int companyId) =>
            context.EmployeeJobRecords.InForce(HrSettings.Today).AnyAsync(j => j.EmployeeId == employeeId && j.CompanyId == companyId);
    }
}
