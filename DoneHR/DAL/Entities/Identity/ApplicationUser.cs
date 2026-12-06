using Microsoft.AspNetCore.Identity;

namespace DAL.Entities.Identity
{
    /// <summary>
    /// A user of the HR System: an HR-only user (no employee file) or an employee account
    /// (EmployeeId set). Users are deactivated, never deleted.
    /// </summary>
    public class ApplicationUser : IdentityUser
    {
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;

        /// <summary>The linked employee file; the Employee table and its foreign key come in phase 3.</summary>
        public int? EmployeeId { get; set; }

        /// <summary>"ar" or "en": the language of messages sent to the user outside a request.</summary>
        public string PreferredLanguage { get; set; } = "ar";

        public DateTime CreatedAt { get; set; }
    }
}
