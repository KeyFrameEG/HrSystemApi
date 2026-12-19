using DAL;
using DAL.Entities.Employees;

namespace BLL.Infrastructure.Employees
{
    /// <summary>A document as the screens show it, with Missing computed by the database (the one place the rule is written).</summary>
    public sealed class DocumentState
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public string EmployeeCode { get; set; } = string.Empty;
        public string EmployeeNameAr { get; set; } = string.Empty;
        public string EmployeeNameEn { get; set; } = string.Empty;
        public int DocumentTypeId { get; set; }
        public string TypeNameAr { get; set; } = string.Empty;
        public string TypeNameEn { get; set; } = string.Empty;
        public bool IsIdentity { get; set; }
        public string? Number { get; set; }
        public DateOnly? IssueDate { get; set; }
        public DateOnly? ExpiryDate { get; set; }
        public string? Notes { get; set; }
        public string? FileName { get; set; }
        public string? FileOriginalName { get; set; }
        public int? ReplacedById { get; set; }
        public int? Replaces { get; set; }
        public DateTime CreatedAt { get; set; }

        /// <summary>An identity document without its number or expiry; any other without a number and a file.</summary>
        public bool Missing { get; set; }

        public string StatusOn(DateOnly today, int alertDays) => DocumentStatuses.Of(Missing, ExpiryDate, today, alertDays);
    }

    public static class DocumentQueries
    {
        public static IQueryable<DocumentState> States(this IQueryable<EmployeeDocument> documents, Context context) =>
            documents.Select(d => new DocumentState
            {
                Id = d.Id,
                EmployeeId = d.EmployeeId,
                EmployeeCode = d.Employee.Code,
                EmployeeNameAr = d.Employee.NameAr,
                EmployeeNameEn = d.Employee.NameEn,
                DocumentTypeId = d.DocumentTypeId,
                TypeNameAr = d.DocumentType.NameAr,
                TypeNameEn = d.DocumentType.NameEn,
                IsIdentity = IdentityNumberRules.IdentityTypes.Contains(d.DocumentType.SystemKey!),
                Number = d.Number,
                IssueDate = d.IssueDate,
                ExpiryDate = d.ExpiryDate,
                Notes = d.Notes,
                FileName = d.File != null ? d.File.StoredName : null,
                FileOriginalName = d.File != null ? d.File.OriginalName : null,
                ReplacedById = d.ReplacedById,
                Replaces = context.EmployeeDocuments.Where(o => o.ReplacedById == d.Id).Select(o => (int?)o.Id).FirstOrDefault(),
                CreatedAt = d.CreatedAt,
                Missing = IdentityNumberRules.IdentityTypes.Contains(d.DocumentType.SystemKey!)
                    ? d.Number == null || d.ExpiryDate == null
                    : d.Number == null && d.FileId == null,
            });

        /// <summary>DocumentStatuses.Of in the database: expired after its day, expiring soon within the alert days.</summary>
        public static IQueryable<DocumentState> WithStatus(this IQueryable<DocumentState> states, string status, DateOnly today, int alertDays)
        {
            var soon = today.AddDays(alertDays);
            return status switch
            {
                DocumentStatuses.MissingData => states.Where(s => s.Missing),
                DocumentStatuses.Expired => states.Where(s => !s.Missing && s.ExpiryDate < today),
                DocumentStatuses.ExpiringSoon => states.Where(s => !s.Missing && s.ExpiryDate >= today && s.ExpiryDate <= soon),
                _ => states.Where(s => !s.Missing && (s.ExpiryDate == null || s.ExpiryDate > soon)),
            };
        }
    }
}
