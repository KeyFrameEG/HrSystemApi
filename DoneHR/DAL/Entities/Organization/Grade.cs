namespace DAL.Entities.Organization
{
    /// <summary>
    /// A grade with its salary band in the system currency; the currency setting is locked once a grade
    /// exists, so a band never changes its meaning. The band rises (minimum, midpoint, maximum). The code
    /// and each name are unique in the installation. It is deactivated, never deleted, and not while an
    /// active position uses it.
    /// </summary>
    public class Grade : BaseEntity
    {
        public string Code { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public string? NameEn { get; set; }
        public decimal MinSalary { get; set; }
        public decimal MidSalary { get; set; }
        public decimal MaxSalary { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
