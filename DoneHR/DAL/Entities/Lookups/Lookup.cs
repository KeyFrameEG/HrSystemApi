namespace DAL.Entities.Lookups
{
    /// <summary>
    /// One value of a reference list. A system value (IsSystem, SystemKey from Helper.Lookups.LookupKeys)
    /// is always active and keeps its key; only its names and order change. Values are deactivated, never deleted.
    /// </summary>
    public class Lookup : BaseEntity
    {
        public int CategoryId { get; set; }
        public LookupCategory Category { get; set; } = null!;
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public int SortOrder { get; set; }

        /// <summary>The country the value belongs to (a bank), or null for a value of every country.</summary>
        public string? CountryCode { get; set; }
    }
}
