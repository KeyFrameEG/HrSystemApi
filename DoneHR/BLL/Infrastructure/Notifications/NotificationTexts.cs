using System.Globalization;
using System.Resources;
using Helper.Resources;

namespace BLL.Infrastructure.Notifications
{
    /// <summary>
    /// The text of a notification in a given language, from SharedResource. A push goes to a user outside
    /// their request, so the language is passed in (the user's PreferredLanguage) instead of being the
    /// request's.
    /// </summary>
    public static class NotificationTexts
    {
        public const string ActorParam = "actor";
        private const string TypeKeyPrefix = "Notification_";
        private const string GroupKeyPrefix = "NotificationGroup_";

        private static readonly ResourceManager Resources = new(typeof(SharedResource));
        private static readonly CultureInfo Arabic = CultureInfo.GetCultureInfo("ar-EG");
        private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");

        /// <summary>"en" gives English; anything else Arabic, the system's default language.</summary>
        public static CultureInfo CultureOf(string language) => language == "en" ? English : Arabic;

        /// <summary>
        /// The type's text with each {name} replaced by its param, and {actor} by the acting user's name.
        /// A type with no text (removed since) shows its type name rather than failing the list.
        /// </summary>
        public static string Render(string type, IReadOnlyDictionary<string, string> parameters, string? actorName, CultureInfo culture)
        {
            var text = Resources.GetString(TypeKeyPrefix + type, culture) ?? type;
            foreach (var (name, value) in parameters)
                text = text.Replace("{" + name + "}", value, StringComparison.Ordinal);
            return text.Replace("{" + ActorParam + "}", actorName ?? string.Empty, StringComparison.Ordinal);
        }

        public static string GroupName(NotificationGroup group, CultureInfo culture) =>
            Resources.GetString(GroupKeyPrefix + group.Key, culture) ?? group.Key;
    }
}
