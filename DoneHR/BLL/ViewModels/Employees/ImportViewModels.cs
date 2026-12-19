using Microsoft.AspNetCore.Http;

namespace BLL.ViewModels.Employees
{
    /// <summary>An .xlsx file (multipart form): the first sheet, headers on row 1.</summary>
    public class UploadImportVM
    {
        public IFormFile? File { get; set; }
    }

    public class ImportColumnVM
    {
        public int Index { get; set; }
        public string Header { get; set; } = string.Empty;
    }

    public class ImportFieldVM
    {
        public string Key { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public bool Required { get; set; }
    }

    /// <summary>The read file: its columns, the fields to map them to, a mapping guessed from the headers, and its first rows.</summary>
    public class ImportUploadedVM
    {
        public int BatchId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public int RowCount { get; set; }
        public List<ImportColumnVM> Columns { get; set; } = [];
        public List<ImportFieldVM> Fields { get; set; } = [];
        public Dictionary<string, int> SuggestedMapping { get; set; } = [];
        public List<ImportPreviewRowVM> Preview { get; set; } = [];
    }

    public class ImportPreviewRowVM
    {
        public int RowNumber { get; set; }
        public List<string> Cells { get; set; } = [];
    }

    /// <summary>Field key to column index; a column maps to one field at most, and every required field is mapped.</summary>
    public class MapImportColumnsVM
    {
        public int BatchId { get; set; }
        public Dictionary<string, int> Mapping { get; set; } = [];
    }

    /// <summary>The first rows as the mapping reads them, by field key.</summary>
    public class ImportMappedVM
    {
        public int BatchId { get; set; }
        public List<ImportMappedRowVM> Preview { get; set; } = [];
    }

    public class ImportMappedRowVM
    {
        public int RowNumber { get; set; }
        public Dictionary<string, string?> Values { get; set; } = [];
    }

    public class ImportBatchIdVM
    {
        public int BatchId { get; set; }
    }

    /// <summary>
    /// A batch's state and every row that has something to say: Warning, NeedsReview, Error, or Failed, with
    /// the row's cells (by column index, for a corrected file) and its issues. Validate, Commit, and
    /// GetErrors return it.
    /// </summary>
    public class ImportReportVM
    {
        public int BatchId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public ImportCountsVM Counts { get; set; } = new();
        public List<ImportColumnVM> Columns { get; set; } = [];
        public List<ImportReportRowVM> Rows { get; set; } = [];
    }

    public class ImportCountsVM
    {
        public int Total { get; set; }
        public int Valid { get; set; }
        public int Warning { get; set; }
        public int NeedsReview { get; set; }
        public int Error { get; set; }
        public int Imported { get; set; }
        public int Failed { get; set; }
    }

    public class ImportReportRowVM
    {
        public int RowNumber { get; set; }
        public string Status { get; set; } = string.Empty;
        public List<string> Cells { get; set; } = [];
        public List<ImportIssueVM> Issues { get; set; } = [];
        public int? EmployeeId { get; set; }
    }

    /// <summary>Field is the import field key, or empty for the row as a whole.</summary>
    public class ImportIssueVM
    {
        public string Field { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }
}
