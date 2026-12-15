namespace DAL.Entities.Organization
{
    /// <summary>
    /// A cost center of a company, used by its departments, the payroll journal, and overtime. The code
    /// is unique in the installation and each name inside the company. It is deactivated, never deleted,
    /// and not while an active department uses it.
    /// </summary>
    public class CostCenter : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public string? NameAr { get; set; }
        public string? NameEn { get; set; }
        public string Code { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }
}
