using BLL.Infrastructure.Settings;
using DAL;
using DAL.Entities.Employees;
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

        /// <summary>A sector manager or department head is an employee in service working for the record's company today.</summary>
        public static Task<bool> CanHeadAsync(this Context context, int employeeId, int companyId) =>
            context.EmployeeJobRecords.InForce(HrSettings.Today).AnyAsync(j => j.EmployeeId == employeeId && j.CompanyId == companyId);
    }
}
