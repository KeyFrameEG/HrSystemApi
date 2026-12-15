namespace BLL.ViewModels.Organization
{
    /// <summary>
    /// Every filter is optional. CompanyId and SectorId narrow the list; IsActive: true or false for
    /// that state only, null for both.
    /// </summary>
    public class GetDepartmentsVM
    {
        public int? CompanyId { get; set; }
        public int? SectorId { get; set; }
        public bool? IsActive { get; set; }

        /// <summary>Part of the Arabic or English name, or of the code.</summary>
        public string? Search { get; set; }
    }

    /// <summary>Names are in the request language (the other name when that one is empty).</summary>
    public class DepartmentVM
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public string? NameEn { get; set; }
        public int CompanyId { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public int SectorId { get; set; }
        public string SectorName { get; set; } = string.Empty;
        public int? ParentId { get; set; }
        public string? ParentName { get; set; }
        public int? CostCenterId { get; set; }
        public string? CostCenterCode { get; set; }
        public string? CostCenterName { get; set; }

        /// <summary>The department head ("الرئيس"), or null.</summary>
        public int? HeadEmployeeId { get; set; }
        public string? HeadName { get; set; }

        /// <summary>Employees in service whose job record in force is in this department.</summary>
        public int EmployeeCount { get; set; }

        public bool IsActive { get; set; }
    }

    /// <summary>Inactive sectors and departments are left out unless asked for. CompanyId narrows the tree to one company.</summary>
    public class GetDepartmentTreeVM
    {
        public int? CompanyId { get; set; }
        public bool IncludeInactive { get; set; }
    }

    /// <summary>A sector with its departments in tree order: each department comes right after its parent, siblings sorted by name.</summary>
    public class SectorTreeVM
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;

        /// <summary>The sector manager's name in the request language ("مدير القطاع"), or null.</summary>
        public string? HeadName { get; set; }

        public bool IsActive { get; set; }
        public List<DepartmentNodeVM> Departments { get; set; } = [];
    }

    /// <summary>Level is 0 for a department directly under its sector, 1 for its sub-departments, and so on.</summary>
    public class DepartmentNodeVM
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int? ParentId { get; set; }
        public int Level { get; set; }
        public int ChildCount { get; set; }

        /// <summary>The department head's name in the request language ("رئيس الإدارة"), or null.</summary>
        public string? HeadName { get; set; }

        public int EmployeeCount { get; set; }

        /// <summary>Open places of the department's active positions (approved minus current, each never below zero).</summary>
        public int VacantCount { get; set; }

        public bool IsActive { get; set; }
    }

    public class AddDepartmentVM
    {
        public string? NameAr { get; set; }
        public string? NameEn { get; set; }
        public string Code { get; set; } = string.Empty;
        public int SectorId { get; set; }
        public int? ParentId { get; set; }
        public int? CostCenterId { get; set; }

        /// <summary>The department head: an employee in service of the sector's company.</summary>
        public int? HeadEmployeeId { get; set; }
    }

    public class EditDepartmentVM : AddDepartmentVM
    {
        public int Id { get; set; }
    }

    public class SetDepartmentActiveVM
    {
        public int Id { get; set; }
        public bool IsActive { get; set; }
    }

    /// <summary>The id of the sector or department whose impact is asked.</summary>
    public class GetImpactVM
    {
        public int Id { get; set; }
    }

    public class DepartmentImpactVM
    {
        /// <summary>Employees in service in the department.</summary>
        public int Employees { get; set; }

        /// <summary>Active positions of the department.</summary>
        public int Positions { get; set; }

        public int SubDepartments { get; set; }
        public int ActiveSubDepartments { get; set; }
        public bool CanDeactivate { get; set; }
        public List<ImpactBlockerVM> Blockers { get; set; } = [];
    }

    public class SectorImpactVM
    {
        public int Departments { get; set; }
        public int ActiveDepartments { get; set; }

        /// <summary>Employees in service in its departments.</summary>
        public int Employees { get; set; }

        public bool CanDeactivate { get; set; }
        public List<ImpactBlockerVM> Blockers { get; set; } = [];
    }

    /// <summary>Inactive cost centers are left out unless asked for (the cost centers list asks; dropdowns do not).</summary>
    public class GetCostCentersVM
    {
        public int? CompanyId { get; set; }
        public bool IncludeInactive { get; set; }
    }

    public class CostCenterVM
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public string? NameEn { get; set; }
        public bool IsActive { get; set; }

        /// <summary>Active departments that use it.</summary>
        public int DepartmentCount { get; set; }
    }

    /// <summary>Id 0 (or absent) adds a cost center; another id edits it.</summary>
    public class SaveCostCenterVM
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }
        public string? NameAr { get; set; }
        public string? NameEn { get; set; }
        public string Code { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }
}
