using DAL.Entities.Files;
using DAL.Entities.Lookups;
using DAL.Security;

namespace DAL.Entities.Employees
{
    /// <summary>
    /// A document of the employee (identity, passport, permit, certificate). The number is encrypted at rest.
    /// An expired document is kept as history with its status, never deleted; a renewed one points to the
    /// document that replaced it (ReplacedById), and only a document without it is current. ExpiryAlertedFor
    /// is the expiry date the daily alert already announced.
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
        public string? Notes { get; set; }

        public int? FileId { get; set; }
        public StoredFile? File { get; set; }

        public int? ReplacedById { get; set; }
        public EmployeeDocument? ReplacedBy { get; set; }

        public DateOnly? ExpiryAlertedFor { get; set; }
    }
}
