namespace BLL.ViewModels.Organization
{
    /// <summary>Every branch unless filtered. CompanyId is a filter of the list, not a scope rule.</summary>
    public class GetLocationsVM
    {
        public int? CompanyId { get; set; }

        /// <summary>A supported country code, in any letter case.</summary>
        public string? Country { get; set; }

        public bool? IsActive { get; set; }
    }

    /// <summary>Name, CompanyName, and CountryName are in the request language (the other name when that one is empty).</summary>
    public class LocationVM
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public string? NameEn { get; set; }
        public int CompanyId { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
        public string CountryName { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public decimal Latitude { get; set; }
        public decimal Longitude { get; set; }
        public int AttendanceRadius { get; set; }
        public string TimeZone { get; set; } = string.Empty;
        public bool IsActive { get; set; }

        /// <summary>Its biometric devices; zero until devices exist (P8-A3).</summary>
        public int DeviceCount { get; set; }

        /// <summary>Its employees in service.</summary>
        public int EmployeeCount { get; set; }
    }

    /// <summary>
    /// The fields of a branch that can be edited. The numbers are nullable so that a missing one is
    /// refused instead of read as zero.
    /// </summary>
    public abstract class LocationDetailsVM
    {
        public string? NameAr { get; set; }
        public string? NameEn { get; set; }
        public string? City { get; set; }
        public string? Address { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }

        /// <summary>In whole meters.</summary>
        public int? AttendanceRadius { get; set; }

        /// <summary>An IANA id, such as Africa/Cairo. Optional.</summary>
        public string? TimeZone { get; set; }
    }

    /// <summary>The branch is added active. Without a time zone it gets its country's.</summary>
    public class AddLocationVM : LocationDetailsVM
    {
        public int CompanyId { get; set; }
        public string? Country { get; set; }
    }

    /// <summary>The company and the country do not change. Without a time zone the branch keeps its own.</summary>
    public class EditLocationVM : LocationDetailsVM
    {
        public int Id { get; set; }
    }

    public class GetLocationVM
    {
        public int Id { get; set; }
    }

    public class LocationImpactVM
    {
        /// <summary>Employees in service working in the branch.</summary>
        public int Employees { get; set; }

        public bool CanDeactivate { get; set; }
        public List<ImpactBlockerVM> Blockers { get; set; } = [];
    }

    public class SetLocationActiveVM
    {
        public int Id { get; set; }
        public bool IsActive { get; set; }
    }

    /// <summary>An active branch of a company, in the companies list; City is its label there ("القاهرة (مصر)").</summary>
    public class CompanyBranchVM
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
        public string CountryName { get; set; } = string.Empty;
    }
}
