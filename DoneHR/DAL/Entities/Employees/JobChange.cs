namespace DAL.Entities.Employees
{
    /// <summary>
    /// A job change (screen ش05) with its effective date. It holds only what it changes: an empty field keeps
    /// the value of the record in force on the date, so a change scheduled before another one still applies
    /// on top of it. Applying it adds a job record (JobRecordId) and closes the one before; a change dated
    /// after today waits as Scheduled for the daily job.
    /// </summary>
    public class JobChange : BaseEntity
    {
        public int EmployeeId { get; set; }
        public Employee Employee { get; set; } = null!;

        public JobChangeType Type { get; set; }
        public DateOnly EffectiveDate { get; set; }
        public string Reason { get; set; } = string.Empty;
        public JobChangeStatus Status { get; set; }

        public int? CompanyId { get; set; }
        public int? LocationId { get; set; }
        public int? DepartmentId { get; set; }
        public int? PositionId { get; set; }
        public int? GradeId { get; set; }
        public int? CostCenterId { get; set; }
        public int? EmploymentTypeId { get; set; }

        /// <summary>A new line manager; or, with NoManagerReason, none (the top of the structure).</summary>
        public int? ManagerEmployeeId { get; set; }
        public string? NoManagerReason { get; set; }

        /// <summary>
        /// The service status before and after, for a suspension, a resumption, and a rehire: a rehire's new
        /// status is chosen when saved, the others are set when the change is applied.
        /// </summary>
        public ServiceStatus? PreviousStatus { get; set; }
        public ServiceStatus? NewStatus { get; set; }

        /// <summary>A rehire's probation end.</summary>
        public DateOnly? ProbationEndDate { get; set; }

        /// <summary>Why a backdated change, or a second change on the same day, was saved anyway.</summary>
        public string? OverrideReason { get; set; }

        public int? JobRecordId { get; set; }
        public EmployeeJobRecord? JobRecord { get; set; }

        /// <summary>The SharedResource key of why the daily job could not apply it.</summary>
        public string? FailureKey { get; set; }
    }

    public enum JobChangeStatus
    {
        Scheduled,
        Applied,
        Cancelled,
        Failed,
    }
}
