namespace BLL.ViewModels.Organization
{
    /// <summary>
    /// Every filter is optional. CompanyId (the department's company) and DepartmentId narrow the list;
    /// IsActive: true or false for that state only, null for both.
    /// </summary>
    public class GetPositionsVM
    {
        public int? CompanyId { get; set; }
        public int? DepartmentId { get; set; }
        public bool? IsActive { get; set; }

        /// <summary>Part of the Arabic or English title.</summary>
        public string? Search { get; set; }
    }

    /// <summary>Names are in the request language (the other name when that one is empty).</summary>
    public class PositionVM
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public string? NameEn { get; set; }
        public int CompanyId { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public int DepartmentId { get; set; }
        public string DepartmentCode { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public int GradeId { get; set; }
        public string GradeCode { get; set; } = string.Empty;
        public string GradeName { get; set; } = string.Empty;
        public string? SuggestedRoleId { get; set; }
        public string? SuggestedRoleName { get; set; }
        public int ApprovedHeadcount { get; set; }

        /// <summary>Employees holding the position; zero until employees exist (Phase 3).</summary>
        public int CurrentHeadcount { get; set; }

        /// <summary>Approved minus current, never below zero; current above approved is an overflow.</summary>
        public int VacantCount { get; set; }

        public bool IsActive { get; set; }
    }

    public class AddPositionVM
    {
        public string? NameAr { get; set; }
        public string? NameEn { get; set; }
        public int DepartmentId { get; set; }
        public int GradeId { get; set; }
        public string? SuggestedRoleId { get; set; }
        public int ApprovedHeadcount { get; set; }
    }

    public class EditPositionVM : AddPositionVM
    {
        public int Id { get; set; }
    }

    public class SetPositionActiveVM
    {
        public int Id { get; set; }
        public bool IsActive { get; set; }
    }

    /// <summary>A role for the suggested role dropdown of the position form; Name is in the request language.</summary>
    public class RoleOptionVM
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>Inactive grades are left out unless asked for (the grades list asks; dropdowns do not).</summary>
    public class GetGradesVM
    {
        public bool IncludeInactive { get; set; }
    }

    /// <summary>The band amounts are null for a user without HrPackage.View; Currency is the system currency.</summary>
    public class GradeVM
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public string? NameEn { get; set; }
        public decimal? MinSalary { get; set; }
        public decimal? MidSalary { get; set; }
        public decimal? MaxSalary { get; set; }
        public string Currency { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }

    /// <summary>Id 0 (or absent) adds a grade; another id edits it.</summary>
    public class SaveGradeVM
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public string? NameEn { get; set; }
        public decimal MinSalary { get; set; }
        public decimal MidSalary { get; set; }
        public decimal MaxSalary { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
