using DAL;
using DAL.Entities.Employees;

namespace BLL.Infrastructure.Employees
{
    /// <summary>The shared reads of contract versions, so the screen, the file, and the alert job agree on "latest", "standing", and the status.</summary>
    public static class ContractQueries
    {
        /// <summary>The last version of each contract: no version follows it.</summary>
        public static IQueryable<EmployeeContract> Latest(this IQueryable<EmployeeContract> contracts, Context context) =>
            contracts.Where(c => !context.EmployeeContracts.Any(n => n.PreviousVersionId == c.Id));

        /// <summary>Signed versions whose term no signed amendment or renewal follows: the terms an employee works under, or will once they start.</summary>
        public static IQueryable<EmployeeContract> Standing(this IQueryable<EmployeeContract> contracts, Context context) =>
            contracts.Where(c => c.Status == ContractStatus.Active && !context.EmployeeContracts.Any(n => n.PreviousVersionId == c.Id
                && (n.Status == ContractStatus.Active || n.Status == ContractStatus.Ended)));

        /// <summary>The status of the day: an active version whose end date has passed is Ended.</summary>
        public static IQueryable<EmployeeContract> WithStatus(this IQueryable<EmployeeContract> contracts, ContractStatus status, DateOnly today) => status switch
        {
            ContractStatus.Active => contracts.Where(c => c.Status == ContractStatus.Active && (c.EndDate == null || c.EndDate >= today)),
            ContractStatus.Ended => contracts.Where(c => c.Status == ContractStatus.Ended || (c.Status == ContractStatus.Active && c.EndDate < today)),
            _ => contracts.Where(c => c.Status == status),
        };

        public static ContractStatus StatusOn(ContractStatus stored, DateOnly? endDate, DateOnly today) =>
            stored == ContractStatus.Active && endDate < today ? ContractStatus.Ended : stored;
    }
}
