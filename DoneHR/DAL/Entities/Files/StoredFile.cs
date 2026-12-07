namespace DAL.Entities.Files
{
    /// <summary>
    /// One private file on disk. The API gives out StoredName only (a server-generated name nobody can
    /// guess); the file opens through a signed URL. CreatedBy is the uploader. A file is never
    /// overwritten: replacing it stores a new one, and the record that pointed to the old one decides
    /// whether it stays (history) or goes.
    /// </summary>
    public class StoredFile : BaseEntity
    {
        /// <summary>The FileArea key; it picks the rule that decides who may open the file.</summary>
        public string Area { get; set; } = string.Empty;

        /// <summary>The id of the record the file belongs to in its area (employee, request, candidate).</summary>
        public int OwnerId { get; set; }

        public string StoredName { get; set; } = string.Empty;

        /// <summary>The folder under the storage root, such as "Employees/15/Documents".</summary>
        public string Folder { get; set; } = string.Empty;

        public string OriginalName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long SizeBytes { get; set; }
    }
}
