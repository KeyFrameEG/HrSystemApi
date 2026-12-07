namespace DAL.Entities.Audit
{
    /// <summary>
    /// One create, update, or delete of a record, written by Context.SaveChanges in the same transaction
    /// as the change. CreatedBy is the user who made it (null for the seeder and jobs) and CreatedAt the
    /// time. Never edited or deleted.
    /// </summary>
    public class AuditLog : BaseEntity
    {
        /// <summary>The entity's class name, such as "Lookup" or "ApplicationUser".</summary>
        public string EntityType { get; set; } = string.Empty;

        /// <summary>The key as text (user ids are text; a two-part key is joined with ",").</summary>
        public string EntityId { get; set; } = string.Empty;

        public string Action { get; set; } = string.Empty;

        /// <summary>A JSON array of {field, old, new}; a sensitive value is written as "***".</summary>
        public string Changes { get; set; } = "[]";
    }

    public static class AuditActions
    {
        public const string Created = "Created";
        public const string Updated = "Updated";
        public const string Deleted = "Deleted";
    }
}
