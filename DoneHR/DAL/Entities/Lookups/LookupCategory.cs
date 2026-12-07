namespace DAL.Entities.Lookups
{
    /// <summary>
    /// A reference list, seeded only (no screen adds one). SystemKey is its key in Helper.Lookups.LookupCategoryKeys.
    /// A category without AllowsCustomValues keeps exactly the values code knows.
    /// </summary>
    public class LookupCategory : BaseEntity
    {
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public bool AllowsCustomValues { get; set; }
        public int SortOrder { get; set; }

        public List<Lookup> Values { get; set; } = [];
    }
}
