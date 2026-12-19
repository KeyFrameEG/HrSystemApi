namespace DAL.Entities.Employees
{
    /// <summary>
    /// An Excel file of employees being imported (screen ش02), seen only by the user who uploaded it. The
    /// file itself is not kept: its headers and rows are. Mapping is the JSON of field key to column index;
    /// each step needs the one before it, and a committed batch changes no more.
    /// </summary>
    public class ImportBatch : BaseEntity
    {
        public string FileName { get; set; } = string.Empty;
        public ImportBatchStatus Status { get; set; }

        /// <summary>The headers of row 1 as a JSON array, by column index.</summary>
        public string Columns { get; set; } = string.Empty;

        public string? Mapping { get; set; }
        public int RowCount { get; set; }
        public int ImportedCount { get; set; }
        public int FailedCount { get; set; }
    }

    public enum ImportBatchStatus
    {
        Uploaded,
        Mapped,
        Validated,
        Committed,
    }
}
