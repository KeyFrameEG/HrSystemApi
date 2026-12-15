using BLL.MangmentOpreation;
using Helper;
using Microsoft.EntityFrameworkCore;

namespace BLL.Infrastructure.Employees
{
    /// <summary>
    /// The country whose rules apply to an employee on a day: the country of their branch in the job record
    /// in force that day. Every country rule (leave, holidays, weekly days off, payroll, bank) reads it, so a
    /// transfer to a branch in another country changes the rules from its effective date.
    /// </summary>
    public interface IEmployeeCountry : IScopedService
    {
        /// <summary>A code of Countries, or null when the employee has no job record in force that day.</summary>
        Task<string?> CountryOnAsync(int employeeId, DateOnly day);
    }

    public class EmployeeCountry : IEmployeeCountry
    {
        private readonly IUnitOfWork _uow;

        public EmployeeCountry(IUnitOfWork uow)
        {
            _uow = uow;
        }

        public Task<string?> CountryOnAsync(int employeeId, DateOnly day) =>
            _uow.DbContext.EmployeeJobRecords
                .Where(j => j.EmployeeId == employeeId && j.EffectiveFrom <= day && (j.EffectiveTo == null || j.EffectiveTo >= day))
                .Select(j => (string?)j.Location.Country)
                .FirstOrDefaultAsync();
    }
}
