namespace BLL.ViewModels.Employees
{
    /// <summary>
    /// A job change (screen ش05), for Preview and Save. Type: Transfer, Promotion, Rehire, Suspend, Resume.
    /// The job fields are what changes: an empty field keeps the current value. A transfer may change the
    /// company, branch, department, position, grade, cost center, employment type, and line manager; a
    /// promotion the position (of the same department) and the grade; a rehire any of them, with its start
    /// status; suspend and resume change only the service status.
    /// </summary>
    public class JobChangeVM
    {
        public int EmployeeId { get; set; }
        public string Type { get; set; } = string.Empty;
        public DateOnly EffectiveDate { get; set; }
        public string Reason { get; set; } = string.Empty;

        public int? CompanyId { get; set; }
        public int? LocationId { get; set; }
        public int? DepartmentId { get; set; }
        public int? PositionId { get; set; }
        public int? GradeId { get; set; }
        public int? CostCenterId { get; set; }
        public int? EmploymentTypeId { get; set; }

        /// <summary>A new line manager; or none with NoManagerReason (the top of the structure).</summary>
        public int? ManagerEmployeeId { get; set; }
        public string? NoManagerReason { get; set; }

        /// <summary>Rehire only: Onboarding, Probation, or Active; and the probation end (the country's default when empty).</summary>
        public string? StartStatus { get; set; }
        public DateOnly? ProbationEndDate { get; set; }

        /// <summary>Confirms a backdated change or a second change on the same day (NeedsConfirmation of the preview).</summary>
        public string? OverrideReason { get; set; }
    }

    /// <summary>The before and after of a job change, and what the user should know before saving it.</summary>
    public class JobChangePreviewVM
    {
        public NamedRefVM Employee { get; set; } = new();
        public string Type { get; set; } = string.Empty;
        public DateOnly EffectiveDate { get; set; }

        /// <summary>The date is after today: saving schedules the change, the current data stays until then.</summary>
        public bool Scheduled { get; set; }

        public EmployeeJobCardVM Before { get; set; } = new();
        public EmployeeJobCardVM After { get; set; } = new();
        public string ServiceStatusBefore { get; set; } = string.Empty;
        public string ServiceStatusAfter { get; set; } = string.Empty;
        public List<JobFieldChangeVM> Changes { get; set; } = [];

        /// <summary>The branch moves to another country: the country's rules apply from the effective date.</summary>
        public CountryChangeVM? CountryChange { get; set; }

        /// <summary>The new position will have more holders than its approved headcount (Org.HeadcountOverflow decides).</summary>
        public bool OverHeadcount { get; set; }

        /// <summary>SameDay, Backdated: saving needs OverrideReason.</summary>
        public List<string> NeedsConfirmation { get; set; } = [];

        /// <summary>The employee's other changes waiting for their date.</summary>
        public List<JobChangeRefVM> ScheduledChanges { get; set; } = [];
    }

    /// <summary>One field of a job change: Before and After for a record field, BeforeText and AfterText for a text (the no-manager reason, the service status).</summary>
    public class JobFieldChangeVM
    {
        public string Field { get; set; } = string.Empty;
        public NamedRefVM? Before { get; set; }
        public NamedRefVM? After { get; set; }
        public string? BeforeText { get; set; }
        public string? AfterText { get; set; }
    }

    public class CountryChangeVM
    {
        public string From { get; set; } = string.Empty;
        public string To { get; set; } = string.Empty;
    }

    public class JobChangeRefVM
    {
        public int Id { get; set; }
        public string Type { get; set; } = string.Empty;
        public DateOnly EffectiveDate { get; set; }
    }

    /// <summary>Status: Applied (added to the history) or Scheduled (waits for its date).</summary>
    public class JobChangeSavedVM
    {
        public int Id { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateOnly EffectiveDate { get; set; }
        public bool OverHeadcount { get; set; }
    }

    public class GetScheduledChangesVM
    {
        /// <summary>One employee's changes; empty for every employee in the user's scope.</summary>
        public int? EmployeeId { get; set; }
    }

    /// <summary>A change waiting for its date (Scheduled), or one the daily job could not apply (Failed, with the reason).</summary>
    public class ScheduledJobChangeVM
    {
        public int Id { get; set; }
        public NamedRefVM Employee { get; set; } = new();
        public string Type { get; set; } = string.Empty;
        public DateOnly EffectiveDate { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string? Failure { get; set; }
        public string? CreatedByNameAr { get; set; }
        public string? CreatedByNameEn { get; set; }
        public DateTime CreatedAt { get; set; }

        /// <summary>Against the job data of today.</summary>
        public List<JobFieldChangeVM> Changes { get; set; } = [];
    }

    public class JobChangeIdVM
    {
        public int Id { get; set; }
    }

    public class GetHistoryVM
    {
        public int EmployeeId { get; set; }

        /// <summary>Any of Hire, Transfer, Promotion, Rehire, Suspend, Resume; empty for all.</summary>
        public List<string> Types { get; set; } = [];

        /// <summary>The effective dates to show, both included.</summary>
        public DateOnly? From { get; set; }
        public DateOnly? To { get; set; }
    }

    /// <summary>
    /// One step of the job history, newest first: a record (Status Applied, with EffectiveTo once a later
    /// change closed it) or a change waiting for its date (Status Scheduled). By: who made it (null for the system).
    /// </summary>
    public class JobHistoryItemVM
    {
        public int Id { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public DateOnly EffectiveFrom { get; set; }
        public DateOnly? EffectiveTo { get; set; }
        public string? Reason { get; set; }
        public string? OverrideReason { get; set; }
        public string? ByNameAr { get; set; }
        public string? ByNameEn { get; set; }
        public DateTime At { get; set; }
        public List<JobFieldChangeVM> Changes { get; set; } = [];
    }
}
