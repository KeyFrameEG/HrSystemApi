using DAL.Entities.Lookups;
using DAL.Security;

namespace DAL.Entities.Employees
{
    /// <summary>
    /// A document of the employee (identity, passport, permit, certificate). The number is encrypted at rest.
    /// An expired document is kept as history with its status, never deleted.
    /// </summary>
    public class EmployeeDocument : BaseEntity
    {
        public int EmployeeId { get; set; }
        public Employee Employee { get; set; } = null!;
        public int DocumentTypeId { get; set; }
        public Lookup DocumentType { get; set; } = null!;

        [Encrypted]
        public string? Number { get; set; }

        public DateOnly? IssueDate { get; set; }
        public DateOnly? ExpiryDate { get; set; }
    }
}
