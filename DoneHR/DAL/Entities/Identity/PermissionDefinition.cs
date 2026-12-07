namespace DAL.Entities.Identity
{
    /// <summary>
    /// The names on screen of one permission and of its group. Written by the seeder from
    /// DAL.Seeder.PermissionCatalog; the grants themselves are AspNetRoleClaims of type "perm".
    /// </summary>
    public class PermissionDefinition : BaseEntity
    {
        public string Key { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public string GroupKey { get; set; } = string.Empty;
        public string GroupNameAr { get; set; } = string.Empty;
        public string GroupNameEn { get; set; } = string.Empty;
        public int SortOrder { get; set; }
    }
}
