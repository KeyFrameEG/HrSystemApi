using Microsoft.AspNetCore.Http;

namespace BLL.ViewModels.Organization
{
    /// <summary>Inactive companies are left out unless asked for (the companies tab asks; the header choice and dropdowns do not).</summary>
    public class GetCompaniesVM
    {
        public bool IncludeInactive { get; set; }
    }

    /// <summary>A row of the companies list. Name is in the request language (the other name when that one is empty).</summary>
    public class CompanyListItemVM
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public string? NameEn { get; set; }
        public string? HeadquartersCity { get; set; }
        public bool IsActive { get; set; }

        /// <summary>Its active sectors.</summary>
        public int SectorCount { get; set; }

        /// <summary>The names of its active sectors in the request language, sorted (the companies tab lists them).</summary>
        public List<string> SectorNames { get; set; } = [];

        /// <summary>Its active branches with their countries, sorted by name (the companies tabs list them).</summary>
        public List<CompanyBranchVM> Branches { get; set; } = [];

        /// <summary>Its employees in service.</summary>
        public int EmployeeCount { get; set; }
    }

    public class GetCompanyVM
    {
        public int Id { get; set; }
    }

    /// <summary>
    /// The company card. Name is in the request language (the other name when that one is empty).
    /// LogoName is the stored name to pass to Files/SignUrls; null when there is no logo.
    /// </summary>
    public class CompanyVM
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public string? NameEn { get; set; }
        public string? HeadquartersCity { get; set; }
        public bool IsActive { get; set; }
        public string? LogoName { get; set; }
        public string? LogoOriginalName { get; set; }
        public string? PrintHeaderAr { get; set; }
        public string? PrintHeaderEn { get; set; }
        public string? PrintFooterAr { get; set; }
        public string? PrintFooterEn { get; set; }
    }

    /// <summary>Sent as multipart/form-data. The company is added active.</summary>
    public class AddCompanyVM
    {
        public string? NameAr { get; set; }
        public string? NameEn { get; set; }
        public string Code { get; set; } = string.Empty;
        public string? HeadquartersCity { get; set; }
        public string? PrintHeaderAr { get; set; }
        public string? PrintHeaderEn { get; set; }
        public string? PrintFooterAr { get; set; }
        public string? PrintFooterEn { get; set; }
        public IFormFile? Logo { get; set; }
    }

    /// <summary>
    /// Sent as multipart/form-data. Every text field is replaced (an empty one clears it). The logo
    /// stays unless a new Logo is sent or RemoveLogo is true.
    /// </summary>
    public class EditCompanyVM : AddCompanyVM
    {
        public int Id { get; set; }
        public bool RemoveLogo { get; set; }
    }

    public class SetCompanyActiveVM
    {
        public int Id { get; set; }
        public bool IsActive { get; set; }
    }

    /// <summary>One thing that blocks a deactivation, with the step that handles it.</summary>
    public class ImpactBlockerVM
    {
        /// <summary>Sectors, CostCenters, Locations, Departments, SubDepartments, Positions, Employees; later parts add their own.</summary>
        public string Type { get; set; } = string.Empty;

        public int Count { get; set; }
        public string Step { get; set; } = string.Empty;
    }

    public class CompanyImpactVM
    {
        public int Sectors { get; set; }
        public int ActiveSectors { get; set; }
        public int CostCenters { get; set; }
        public int ActiveCostCenters { get; set; }
        public int Locations { get; set; }
        public int ActiveLocations { get; set; }

        /// <summary>Employees in service of the company.</summary>
        public int Employees { get; set; }

        public bool CanDeactivate { get; set; }
        public List<ImpactBlockerVM> Blockers { get; set; } = [];
    }

    /// <summary>
    /// Inactive sectors are left out unless asked for (the sectors tab asks; dropdowns do not).
    /// CompanyId is a filter of the list, not a scope rule.
    /// </summary>
    public class GetSectorsVM
    {
        public int? CompanyId { get; set; }
        public bool IncludeInactive { get; set; }
    }

    /// <summary>Name and CompanyName are in the request language (the other name when that one is empty).</summary>
    public class SectorVM
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public string? NameEn { get; set; }
        public bool IsActive { get; set; }

        /// <summary>All its departments, inactive included (the sectors tab counts them all).</summary>
        public int DepartmentCount { get; set; }

        /// <summary>The sector manager ("مدير القطاع"), or null.</summary>
        public int? HeadEmployeeId { get; set; }
        public string? HeadName { get; set; }

        /// <summary>Employees in service in its departments.</summary>
        public int EmployeeCount { get; set; }
    }

    public class AddSectorVM
    {
        public int CompanyId { get; set; }
        public string? NameAr { get; set; }
        public string? NameEn { get; set; }
        public string Code { get; set; } = string.Empty;

        /// <summary>The sector manager: an employee in service of the company.</summary>
        public int? HeadEmployeeId { get; set; }
    }

    public class EditSectorVM : AddSectorVM
    {
        public int Id { get; set; }
    }

    public class SetSectorActiveVM
    {
        public int Id { get; set; }
        public bool IsActive { get; set; }
    }
}
