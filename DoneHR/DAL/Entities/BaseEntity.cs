namespace DAL.Entities
{
    /// <summary>
    /// Base of every HR entity: audit fields (filled by Context.SaveChanges), soft delete,
    /// and the system flags of seeded rows (IsSystem rows cannot be deleted; SystemKey is
    /// the stable key code looks them up by).
    /// </summary>
    public abstract class BaseEntity
    {
        public int Id { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? UpdatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public bool IsDeleted { get; set; }
        public bool IsSystem { get; set; }
        public string? SystemKey { get; set; }
    }
}
