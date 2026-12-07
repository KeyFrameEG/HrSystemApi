namespace BLL.ViewModels.Lookups
{
    /// <summary>Category is a key of Helper.Lookups.LookupCategoryKeys. Inactive values are left out unless asked for.</summary>
    public class GetLookupsVM
    {
        public string Category { get; set; } = string.Empty;
        public bool IncludeInactive { get; set; }
    }

    /// <summary>A value of a list. Name is in the request language; SystemKey is set on system values only.</summary>
    public class LookupVM
    {
        public int Id { get; set; }
        public string? SystemKey { get; set; }
        public string Name { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public bool IsSystem { get; set; }
        public bool IsActive { get; set; }
        public int SortOrder { get; set; }
    }

    /// <summary>A row of the lookups tab: a list, how many values it has, and whether values can be added to it.</summary>
    public class LookupCategoryVM
    {
        public string Key { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public bool AllowsCustomValues { get; set; }
        public int ValuesCount { get; set; }
        public int ActiveValuesCount { get; set; }
    }

    /// <summary>A new value goes to the end of its list.</summary>
    public class AddLookupVM
    {
        public string Category { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
    }

    /// <summary>Names and order only; a system value keeps its SystemKey.</summary>
    public class EditLookupVM
    {
        public int Id { get; set; }
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public int SortOrder { get; set; }
    }

    public class SetLookupActiveVM
    {
        public int Id { get; set; }
        public bool IsActive { get; set; }
    }
}
