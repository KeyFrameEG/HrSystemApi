using DAL.Entities.Identity;

namespace DAL.Entities.Notifications
{
    /// <summary>
    /// One notification for one user. The text is not stored: it is built from Type and Params in the
    /// reader's language when it is read or pushed. CreatedBy is the user whose action raised it.
    /// </summary>
    public class Notification : BaseEntity
    {
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        public string Type { get; set; } = string.Empty;

        /// <summary>A JSON object of text values, such as {"request":"LV-1031"}.</summary>
        public string Params { get; set; } = "{}";

        /// <summary>The record the notification opens, such as "HrRequest" and its id.</summary>
        public string? EntityType { get; set; }
        public int? EntityId { get; set; }

        public bool IsRead { get; set; }
        public DateTime? ReadAt { get; set; }
    }
}
