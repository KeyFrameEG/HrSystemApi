namespace BLL.Infrastructure.Notifications
{
    /// <summary>
    /// What a user switches on or off in the notification settings: every type belongs to one group.
    /// A mandatory group reaches the user whatever their setting.
    /// </summary>
    public sealed record NotificationGroup(string Key, bool IsMandatory);

    /// <summary>The groups of the notification settings screen, in screen order.</summary>
    public static class NotificationGroups
    {
        public static readonly NotificationGroup AwaitingDecision = new("AwaitingDecision", IsMandatory: true);
        public static readonly NotificationGroup RequestDecision = new("RequestDecision", IsMandatory: false);
        public static readonly NotificationGroup EscalationAndDelegation = new("EscalationAndDelegation", IsMandatory: true);
        public static readonly NotificationGroup Expiry = new("Expiry", IsMandatory: false);
        public static readonly NotificationGroup Payslip = new("Payslip", IsMandatory: false);
        public static readonly NotificationGroup Appraisal = new("Appraisal", IsMandatory: false);
        public static readonly NotificationGroup ChecklistItem = new("ChecklistItem", IsMandatory: false);

        public static readonly IReadOnlyList<NotificationGroup> All =
            [AwaitingDecision, RequestDecision, EscalationAndDelegation, Expiry, Payslip, Appraisal, ChecklistItem];

        public static NotificationGroup? Find(string key) =>
            All.FirstOrDefault(group => group.Key.Equals(key, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Every notification type with its group. A part that raises a notification adds its type here and
    /// its text to both SharedResource files under "Notification_{Type}", with placeholders such as
    /// {request} filled from the notification's params and {actor} from the name of the user who acted.
    /// A text never holds a salary amount, a medical reason, or a sensitive file name.
    /// </summary>
    public static class NotificationTypes
    {
        private static readonly Dictionary<string, NotificationGroup> GroupByType = new(StringComparer.Ordinal)
        {
        };

        /// <summary>Throws for a type that is not registered here: a programming error, not a user's.</summary>
        public static NotificationGroup GroupOf(string type) =>
            GroupByType.TryGetValue(type, out var group)
                ? group
                : throw new ArgumentException($"Notification type '{type}' is not registered in NotificationTypes.", nameof(type));
    }
}
