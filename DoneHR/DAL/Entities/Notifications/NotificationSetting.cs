using DAL.Entities.Identity;

namespace DAL.Entities.Notifications
{
    /// <summary>A user's choice for one notification group; a group with no row is on.</summary>
    public class NotificationSetting : BaseEntity
    {
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        public string Group { get; set; } = string.Empty;
        public bool IsEnabled { get; set; }
    }
}
