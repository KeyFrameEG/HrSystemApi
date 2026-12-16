using Helper;

namespace BLL.ViewModels.Employees
{
    /// <summary>
    /// The directory filters (screen ش02). Search: part of a name (Arabic spelling ignored) or of the code.
    /// Without ServiceStatus the list holds employees in service; an ended status (Resigned, Terminated)
    /// lists only for HR (HrEmployee.List, HrEmployee.ViewAll). SortBy is one of code (the default), nameAr,
    /// nameEn, hireDate, serviceStatus.
    /// </summary>
    public class GetEmployeesVM : PagingParameters
    {
        public string? Search { get; set; }
        public int? CompanyId { get; set; }
        public int? SectorId { get; set; }
        public int? DepartmentId { get; set; }
        public int? PositionId { get; set; }
        public int? ManagerEmployeeId { get; set; }
        public int? LocationId { get; set; }
        public int? EmploymentTypeId { get; set; }
        public string? ServiceStatus { get; set; }
    }

    /// <summary>
    /// A directory row: the employee and their job record of today (the last one for an employee whose service
    /// ended, the first one for a hire still ahead). Identity, bank, and pay are never list columns.
    /// Availability holds the daily badges (OnLeave, Offboarding), filled once leave and offboarding exist.
    /// </summary>
    public class EmployeeListItemVM
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;

        /// <summary>The stored name of the photo, to sign through Files/SignUrls; null without a photo.</summary>
        public string? PhotoFileName { get; set; }

        public NamedRefVM Company { get; set; } = new();
        public BranchRefVM Location { get; set; } = new();
        public NamedRefVM Sector { get; set; } = new();
        public NamedRefVM Department { get; set; } = new();
        public NamedRefVM Position { get; set; } = new();
        public NamedRefVM? Manager { get; set; }
        public NamedRefVM? EmploymentType { get; set; }
        public DateOnly HireDate { get; set; }
        public string ServiceStatus { get; set; } = string.Empty;
        public List<string> Availability { get; set; } = [];
    }

    /// <summary>
    /// The org chart (screen ش12). CompanyId keeps one company, SectorId one sector, Search the employees
    /// whose name or code matches. Inactive sectors and departments are left out unless asked for.
    /// </summary>
    public class GetOrgChartVM
    {
        public int? CompanyId { get; set; }
        public int? SectorId { get; set; }
        public string? Search { get; set; }
        public bool IncludeInactive { get; set; }
    }

    /// <summary>The tree (group, companies, sectors, departments) and the same departments as a flat list for mobile and keyboard use.</summary>
    public class OrgChartVM
    {
        public string Currency { get; set; } = string.Empty;
        public List<OrgChartCompanyVM> Companies { get; set; } = [];
        public List<OrgChartRowVM> List { get; set; } = [];
    }

    public class OrgChartCompanyVM
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public List<OrgChartBranchVM> Branches { get; set; } = [];
        public List<OrgChartSectorVM> Sectors { get; set; } = [];
    }

    public class OrgChartBranchVM
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
    }

    public class OrgChartSectorVM
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? HeadName { get; set; }
        public bool IsActive { get; set; }

        /// <summary>In tree order: each department right after its parent (Level and ParentId give the nesting).</summary>
        public List<OrgChartDepartmentVM> Departments { get; set; } = [];
    }

    /// <summary>
    /// A department card. EmployeeCount counts everyone in service (as the organization screens do);
    /// Employees lists only those in the user's scope, without sensitive data. Vacancies: the positions
    /// with open places (approved headcount minus holders).
    /// </summary>
    public class OrgChartDepartmentVM
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int? ParentId { get; set; }
        public int Level { get; set; }
        public string? HeadName { get; set; }
        public int EmployeeCount { get; set; }
        public int VacantCount { get; set; }
        public bool IsActive { get; set; }
        public List<OrgChartEmployeeVM> Employees { get; set; } = [];
        public List<OrgChartVacancyVM> Vacancies { get; set; } = [];
    }

    public class OrgChartEmployeeVM
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string PositionName { get; set; } = string.Empty;
        public List<string> Availability { get; set; } = [];
    }

    public class OrgChartVacancyVM
    {
        public int PositionId { get; set; }
        public string PositionName { get; set; } = string.Empty;
        public int VacantCount { get; set; }
    }

    /// <summary>A row of the list view: sector, department, the department above, head, and employees in service.</summary>
    public class OrgChartRowVM
    {
        public int DepartmentId { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string SectorName { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public string? ParentDepartmentName { get; set; }
        public string? HeadName { get; set; }
        public int EmployeeCount { get; set; }
    }

    /// <summary>
    /// The typed search of every field that chooses an employee. Purpose (EmployeePickerPurposes) decides who
    /// is returned and the permission it needs. EmployeeId (Manager): the employee being edited, left out with
    /// their reports. LocationId (DeviceUser): the device's branch. Empty Search gives the first page.
    /// </summary>
    public class GetEmployeePickerVM
    {
        public string? Search { get; set; }
        public string Purpose { get; set; } = string.Empty;
        public int? CompanyId { get; set; }
        public int? EmployeeId { get; set; }
        public int? LocationId { get; set; }
    }

    public class EmployeePickerItemVM
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public NamedRefVM Department { get; set; } = new();
        public BranchRefVM Location { get; set; } = new();
        public string ServiceStatus { get; set; } = string.Empty;
    }
}
