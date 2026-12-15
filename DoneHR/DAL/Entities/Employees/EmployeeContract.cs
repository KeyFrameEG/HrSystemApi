using DAL.Entities.Files;
using DAL.Entities.Lookups;

namespace DAL.Entities.Employees
{
    /// <summary>
    /// A work contract of an employee. The first one is saved with the employee (P3-A2); it starts on the
    /// hire date. A fixed-term contract has an end date, an indefinite one has none.
    /// </summary>
    public class EmployeeContract : BaseEntity
    {
        public int EmployeeId { get; set; }
        public Employee Employee { get; set; } = null!;

        public int ContractTypeId { get; set; }
        public Lookup ContractType { get; set; } = null!;

        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public int? NoticeDays { get; set; }
        public int? WeeklyHours { get; set; }

        public int? FileId { get; set; }
        public StoredFile? File { get; set; }
    }
}
