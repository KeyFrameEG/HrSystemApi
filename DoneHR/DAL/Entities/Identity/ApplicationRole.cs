using Microsoft.AspNetCore.Identity;

namespace DAL.Entities.Identity
{
    /// <summary>
    /// A dynamic role. Seeded system roles have IsSystem (cannot be deleted) and a SystemKey that
    /// code finds them by; code never checks a role by its name.
    /// </summary>
    public class ApplicationRole : IdentityRole
    {
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public bool IsSystem { get; set; }
        public string? SystemKey { get; set; }
    }
}
