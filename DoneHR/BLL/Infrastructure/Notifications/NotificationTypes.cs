using BLL.Infrastructure.Employees;
using Helper.Notifications;

namespace BLL.Infrastructure.Notifications
{
    /// <summary>
    /// What a user switches on or off in the notification settings: every type belongs to one group. HR
    /// chooses which groups are mandatory (setting Alerts.MandatoryNotificationGroups); a mandatory group
    /// reaches the user whatever their own setting.
    /// </summary>
    public sealed record NotificationGroup(string Key);

    /// <summary>The groups of the notification settings screen, in screen order.</summary>
    public static class NotificationGroups
    {
        public static readonly NotificationGroup AwaitingDecision = new(NotificationGroupKeys.AwaitingDecision);
        public static readonly NotificationGroup RequestDecision = new(NotificationGroupKeys.RequestDecision);
        public static readonly NotificationGroup EscalationAndDelegation = new(NotificationGroupKeys.EscalationAndDelegation);
        public static readonly NotificationGroup Expiry = new(NotificationGroupKeys.Expiry);
        public static readonly NotificationGroup Payslip = new(NotificationGroupKeys.Payslip);
        public static readonly NotificationGroup Appraisal = new(NotificationGroupKeys.Appraisal);
        public static readonly NotificationGroup ChecklistItem = new(NotificationGroupKeys.ChecklistItem);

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
            [DocumentExpiryAlerts.NotificationType] = NotificationGroups.Expiry,
            [ContractExpiryAlerts.NotificationType] = NotificationGroups.Expiry,
            [OnboardingChecklists.NotificationType] = NotificationGroups.ChecklistItem,
        };

        /// <summary>Throws for a type that is not registered here: a programming error, not a user's.</summary>
        public static NotificationGroup GroupOf(string type) =>
            GroupByType.TryGetValue(type, out var group)
                ? group
                : throw new ArgumentException($"Notification type '{type}' is not registered in NotificationTypes.", nameof(type));
    }
}
