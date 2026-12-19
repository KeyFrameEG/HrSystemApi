using DAL.Entities.Organization;
using DAL.Security;

namespace DAL.Entities.Employees
{
    /// <summary>
    /// A letter issued to an employee: its reference (the company's code, the year, and a number counted per
    /// company and year), the HTML it was made from, and the employee document that holds its PDF. The HTML
    /// is encrypted at rest because a salary certificate carries the pay; HasSalary keeps its file from who
    /// may not see the pay. IssueKey makes a retried issue return the same letter. CreatedBy is the issuer.
    /// </summary>
    public class IssuedLetter : BaseEntity
    {
        public int EmployeeId { get; set; }
        public Employee Employee { get; set; } = null!;

        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public LetterType Type { get; set; }
        public string Language { get; set; } = string.Empty;
        public string? Recipient { get; set; }
        public bool HasSalary { get; set; }

        public int Year { get; set; }
        public int Number { get; set; }
        public string Reference { get; set; } = string.Empty;
        public DateOnly IssueDate { get; set; }

        [Encrypted]
        public string Html { get; set; } = string.Empty;

        public int DocumentId { get; set; }
        public EmployeeDocument Document { get; set; } = null!;

        public Guid IssueKey { get; set; }
    }
}
