namespace BLL.ViewModels.Notifications
{
    /// <summary>The bell's list, newest first; no sorting options.</summary>
    public class GetMyNotificationsVM
    {
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public bool UnreadOnly { get; set; }
    }

    public class NotificationVM
    {
        public int Id { get; set; }
        public string Type { get; set; } = string.Empty;

        /// <summary>In the reader's language.</summary>
        public string Text { get; set; } = string.Empty;

        public Dictionary<string, string> Params { get; set; } = [];
        public string? EntityType { get; set; }
        public int? EntityId { get; set; }
        public string? ActorName { get; set; }
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class MyNotificationsVM
    {
        public List<NotificationVM> Notifications { get; set; } = [];
        public int UnreadCount { get; set; }
    }

    /// <summary>Either the ids to mark read, or All for every unread notification of the user.</summary>
    public class MarkReadVM
    {
        public List<int>? Ids { get; set; }
        public bool All { get; set; }
    }

    public class NotificationSettingVM
    {
        public string Group { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool IsEnabled { get; set; }
        public bool IsMandatory { get; set; }
    }

    public class SaveNotificationSettingsVM
    {
        public List<NotificationGroupChoiceVM> Settings { get; set; } = [];
    }

    public class NotificationGroupChoiceVM
    {
        public string Group { get; set; } = string.Empty;
        public bool IsEnabled { get; set; }
    }
}
