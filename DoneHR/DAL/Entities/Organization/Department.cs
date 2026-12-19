using DAL.Entities.Employees;

namespace DAL.Entities.Organization
{
    /// <summary>
    /// A department in its sector's tree. A sub-department is in its parent's sector, the tree never
    /// loops, and a department stays in its sector's company. An active department has an active sector,
    /// parent, and cost center, and its cost center is of the same company. The code is unique, and each
    /// name is unique among the departments with the same sector and parent. A department is
    /// deactivated, never deleted.
    /// </summary>
    public class Department : BaseEntity
    {
        public string? NameAr { get; set; }
        public string? NameEn { get; set; }
        public string Code { get; set; } = string.Empty;

        public int SectorId { get; set; }
        public Sector Sector { get; set; } = null!;

        public int? ParentDepartmentId { get; set; }
        public Department? ParentDepartment { get; set; }

        /// <summary>The department head: an employee in service of the department's company.</summary>
        public int? HeadEmployeeId { get; set; }
        public Employee? HeadEmployee { get; set; }

        public int? CostCenterId { get; set; }
        public CostCenter? CostCenter { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
