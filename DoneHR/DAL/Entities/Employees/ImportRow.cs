namespace DAL.Entities.Employees
{
    /// <summary>
    /// One data row of an import file. Cells is the JSON array of its values as text (dates as yyyy-MM-dd);
    /// Issues the JSON of what the checks or the commit found, in the uploader's language. UserName is the
    /// account name the checks chose; RequestId makes a commit that is run again return the employee
    /// already made instead of a second one.
    /// </summary>
    public class ImportRow : BaseEntity
    {
        public int BatchId { get; set; }
        public ImportBatch Batch { get; set; } = null!;

        /// <summary>The Excel row number, as HR sees it.</summary>
        public int RowNumber { get; set; }

        public string Cells { get; set; } = string.Empty;
        public ImportRowStatus Status { get; set; }
        public string? Issues { get; set; }
        public string? UserName { get; set; }
        public Guid RequestId { get; set; }

        public int? EmployeeId { get; set; }
        public Employee? Employee { get; set; }
    }

    /// <summary>
    /// Valid and Warning rows are imported; NeedsReview (a value only similar to a known one) and Error rows
    /// are not. Imported and Failed are the commit's result.
    /// </summary>
    public enum ImportRowStatus
    {
        Pending,
        Valid,
        Warning,
        NeedsReview,
        Error,
        Imported,
        Failed,
    }
}
