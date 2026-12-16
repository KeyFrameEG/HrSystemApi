using DAL.Entities.Lookups;

namespace DAL.Entities.Employees
{
    /// <summary>A company asset that can be handed to an employee: its type, description, and serial or number (unique when given). It is deactivated, never deleted.</summary>
    public class Asset : BaseEntity
    {
        public int AssetTypeId { get; set; }
        public Lookup AssetType { get; set; } = null!;

        public string Description { get; set; } = string.Empty;
        public string? SerialNumber { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
