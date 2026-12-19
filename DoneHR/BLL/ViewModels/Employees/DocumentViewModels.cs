using BLL.Infrastructure.Employees;
using Helper;
using Microsoft.AspNetCore.Http;

namespace BLL.ViewModels.Employees
{
    /// <summary>
    /// The documents screen (ش09). EmployeeId keeps one employee's documents; Status is Valid, ExpiringSoon,
    /// Expired, or MissingData; Search matches the employee's name or code. Replaced documents (history) are
    /// left out unless IncludeReplaced.
    /// </summary>
    public class GetDocumentsVM : PagingParameters
    {
        public int? EmployeeId { get; set; }
        public int? DocumentTypeId { get; set; }
        public string? Status { get; set; }
        public string? Search { get; set; }
        public bool IncludeReplaced { get; set; }
    }

    /// <summary>The page of documents and the counters of the current documents by status, before the status filter.</summary>
    public class DocumentsPageVM
    {
        public DocumentCountsVM Counts { get; set; } = new();
        public List<DocumentVM> Documents { get; set; } = [];
    }

    public class DocumentCountsVM
    {
        public int Valid { get; set; }
        public int ExpiringSoon { get; set; }
        public int Expired { get; set; }
        public int MissingData { get; set; }
    }

    /// <summary>
    /// A document. The number shows its last characters only, and an identity document's number only to who
    /// sees the identity group. ReplacedById: the document that replaced this one (history); Replaces: the one
    /// this document replaced.
    /// </summary>
    public class DocumentVM
    {
        public int Id { get; set; }
        public NamedRefVM Employee { get; set; } = new();
        public NamedRefVM DocumentType { get; set; } = new();
        public bool IsIdentity { get; set; }
        public string? Number { get; set; }
        public DateOnly? IssueDate { get; set; }
        public DateOnly? ExpiryDate { get; set; }
        public string? Notes { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? FileName { get; set; }
        public string? FileOriginalName { get; set; }
        public int? ReplacedById { get; set; }
        public int? Replaces { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>The number of an identity document, through the field group filter.</summary>
    public class IdentityNumberVM
    {
        [FieldGroup("Identity")]
        public string? Number { get; set; }
    }

    /// <summary>A new document (multipart form). An identity type (national id, passport, residence or work permit) has one current document per employee.</summary>
    public class AddDocumentVM : DocumentDataVM
    {
        public int EmployeeId { get; set; }
        public int DocumentTypeId { get; set; }
    }

    /// <summary>A renewed document (multipart form): a new document of the same type; the old one stays as history.</summary>
    public class ReplaceDocumentVM : DocumentDataVM
    {
        public int Id { get; set; }
    }

    public class DocumentDataVM
    {
        public string? Number { get; set; }
        public DateOnly? IssueDate { get; set; }
        public DateOnly? ExpiryDate { get; set; }
        public string? Notes { get; set; }
        public IFormFile? File { get; set; }
    }

    /// <summary>Current documents that expire within Days (empty: Alerts.DocumentExpiryDays) or have expired, soonest first.</summary>
    public class GetExpiringVM
    {
        public int? Days { get; set; }
    }
}
