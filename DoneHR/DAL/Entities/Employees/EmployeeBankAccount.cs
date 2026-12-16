using DAL.Entities.Lookups;
using DAL.Security;

namespace DAL.Entities.Employees
{
    /// <summary>The account the employee's pay goes to: one per employee, its IBAN encrypted at rest.</summary>
    public class EmployeeBankAccount : BaseEntity
    {
        public int EmployeeId { get; set; }
        public Employee Employee { get; set; } = null!;
        public int BankId { get; set; }
        public Lookup Bank { get; set; } = null!;
        public string AccountHolderName { get; set; } = string.Empty;

        [Encrypted]
        public string Iban { get; set; } = string.Empty;
    }
}
