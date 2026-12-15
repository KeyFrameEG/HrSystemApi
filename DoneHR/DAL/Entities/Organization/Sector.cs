using DAL.Entities.Employees;

namespace DAL.Entities.Organization
{
    /// <summary>
    /// The top level under a company; every department belongs to one. The code is unique in the
    /// installation and each name inside the company. A sector is deactivated, never deleted.
    /// </summary>
    public class Sector : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public string? NameAr { get; set; }
        public string? NameEn { get; set; }
        public string Code { get; set; } = string.Empty;

        /// <summary>The sector manager: an employee in service of the sector's company.</summary>
        public int? HeadEmployeeId { get; set; }
        public Employee? HeadEmployee { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
