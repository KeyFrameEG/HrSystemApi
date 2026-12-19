using DAL.Entities.Files;
using DAL.Entities.Lookups;
using DAL.Security;

namespace DAL.Entities.Employees
{
    /// <summary>
    /// One version of a work contract of an employee. The first contract is saved with the employee (P3-A2) and
    /// starts on the hire date. A fixed-term contract has an end date, an indefinite one has none. An amendment
    /// or a renewal adds the next version (PreviousVersionId) and keeps the earlier ones as they were;
    /// FirstVersionId names the contract all its versions belong to (null on the first). PayTerms belongs to the
    /// salary field group and is encrypted at rest. ExpiryAlertedFor is the end date already announced to HR.
    /// </summary>
    public class EmployeeContract : BaseEntity
    {
        public int EmployeeId { get; set; }
        public Employee Employee { get; set; } = null!;

        public int ContractTypeId { get; set; }
        public Lookup ContractType { get; set; } = null!;

        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public int? ProbationDays { get; set; }
        public int? NoticeDays { get; set; }
        public int? WeeklyHours { get; set; }

        [Encrypted]
        public string? PayTerms { get; set; }

        public ContractStatus Status { get; set; }
        public ContractChange Change { get; set; }
        public int Version { get; set; } = 1;

        public int? FirstVersionId { get; set; }
        public EmployeeContract? FirstVersion { get; set; }

        public int? PreviousVersionId { get; set; }
        public EmployeeContract? PreviousVersion { get; set; }

        public int? FileId { get; set; }
        public StoredFile? File { get; set; }

        public DateOnly? ExpiryAlertedFor { get; set; }
    }

    /// <summary>
    /// The signature statuses are recorded by HR; nothing is signed electronically. Ended is stored when an
    /// amendment takes over a version; an active version whose end date has passed is shown as Ended too.
    /// </summary>
    public enum ContractStatus
    {
        Draft,
        AwaitingSignature,
        Active,
        Ended,
    }

    /// <summary>How a version came: the contract's first version, an amendment of the version before, or a renewal after it.</summary>
    public enum ContractChange
    {
        Original,
        Amendment,
        Renewal,
    }
}
