using DAL.Entities.Files;
using DAL.Entities.Lookups;

namespace DAL.Entities.Employees
{
    /// <summary>
    /// An employee file. The code is unique and kept for life (also when transferred or rehired). The job
    /// data lives in effective-dated job records and the status in its history; the user account points
    /// to the file (ApplicationUser.EmployeeId), one account per file.
    /// </summary>
    public class Employee : BaseEntity, ISearchableNames
    {
        public string Code { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public string SearchName { get; set; } = string.Empty;

        public int? GenderId { get; set; }
        public Lookup? Gender { get; set; }
        public DateOnly? BirthDate { get; set; }
        public int? NationalityId { get; set; }
        public Lookup? Nationality { get; set; }
        public int? MaritalStatusId { get; set; }
        public Lookup? MaritalStatus { get; set; }

        /// <summary>Kept only when a policy needs it.</summary>
        public int? ReligionId { get; set; }
        public Lookup? Religion { get; set; }

        public string? PersonalEmail { get; set; }
        public string? PersonalPhone { get; set; }
        public string? WorkPhone { get; set; }
        public string? Address { get; set; }

        public int? PhotoFileId { get; set; }
        public StoredFile? Photo { get; set; }

        public ServiceStatus ServiceStatus { get; set; }
        public DateOnly HireDate { get; set; }
        public DateOnly? ProbationEndDate { get; set; }

        /// <summary>The key the creating request sent: a retried save finds the employee it already made.</summary>
        public Guid? CreationRequestId { get; set; }
    }
}
