using DAL.Entities.Files;

namespace DAL.Entities.Organization
{
    /// <summary>
    /// One of the companies of the installation. A company has no country: each of its branches is in
    /// one (P2-A4). The seeder creates the first company once; HR edits it and adds the others. Code and
    /// each name are unique; a company is deactivated, never deleted.
    /// </summary>
    public class Company : BaseEntity
    {
        public const string FirstCompanyCode = "MAIN";

        public string? NameAr { get; set; }
        public string? NameEn { get; set; }
        public string Code { get; set; } = string.Empty;
        public string? HeadquartersCity { get; set; }

        /// <summary>The logo printed on its employees' letters and payslips; a replaced logo is soft deleted, not removed.</summary>
        public int? LogoFileId { get; set; }
        public StoredFile? LogoFile { get; set; }

        public string? PrintHeaderAr { get; set; }
        public string? PrintHeaderEn { get; set; }
        public string? PrintFooterAr { get; set; }
        public string? PrintFooterEn { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
