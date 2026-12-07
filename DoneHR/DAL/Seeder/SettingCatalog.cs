using Helper.Notifications;

namespace DAL.Seeder
{
    /// <summary>The two countries an installation can serve (one per installation, plan section 2.9).</summary>
    public static class Countries
    {
        public const string Egypt = "EG";
        public const string Saudi = "SA";

        public static readonly string[] All = [Egypt, Saudi];
    }

    public static class SettingSections
    {
        public const string General = "general";
        public const string Alerts = "alerts";
        public const string Retention = "retention";
        public const string Features = "features";

        public static readonly string[] All = [General, Alerts, Retention, Features];
    }

    public enum SettingType
    {
        Text,
        Integer,
        Boolean,

        /// <summary>One of Options.</summary>
        Choice,

        /// <summary>Several of Options, comma separated, in Options order.</summary>
        MultiChoice,

        /// <summary>A three-letter ISO currency code.</summary>
        Currency,

        /// <summary>A code pattern with one number placeholder of zeros, such as "EMP-{0000}".</summary>
        CodePattern,
    }

    /// <param name="EgyptValue">The value an Egyptian installation starts with.</param>
    /// <param name="SaudiValue">The value a Saudi installation starts with.</param>
    public sealed record SettingEntry(
        string Key,
        string Section,
        SettingType Type,
        string EgyptValue,
        string SaudiValue,
        string[]? Options = null,
        int Min = 0,
        int Max = int.MaxValue,
        bool IsReadOnly = false)
    {
        public string StartingValue(string country) => country == Countries.Saudi ? SaudiValue : EgyptValue;
    }

    /// <summary>A phase that can be switched off for an installation; its setting is "Features.{Key}".</summary>
    public sealed record FeatureEntry(int Phase, string Key)
    {
        public string SettingKey => "Features." + Key;
    }

    public static class SettingKeys
    {
        public const string Country = "General.Country";
        public const string Currency = "General.Currency";
        public const string WeeklyOffDays = "General.WeeklyOffDays";
        public const string DefaultLanguage = "General.DefaultLanguage";
        public const string ShowHijriDates = "General.ShowHijriDates";
        public const string EmployeeCodePattern = "General.EmployeeCodePattern";
        public const string TaskCoverage = "Leave.TaskCoverage";
        public const string DocumentExpiryDays = "Alerts.DocumentExpiryDays";
        public const string ContractExpiryDays = "Alerts.ContractExpiryDays";
        public const string ProbationEndDays = "Alerts.ProbationEndDays";
        public const string MandatoryNotificationGroups = "Alerts.MandatoryNotificationGroups";
        public const string RetentionYears = "Retention.YearsAfterLeaving";
        public const string RetentionAction = "Retention.Action";
    }

    /// <summary>
    /// Every company setting with the value each country's installation starts with (plan section 2.9).
    /// The seeder gives a new installation the values of its country once; after that HR edits them. A
    /// setting added here later is added to existing installations with its starting value.
    /// </summary>
    public static class SettingCatalog
    {
        private const string FridayAndSaturday = "Friday,Saturday";

        private static readonly string[] WeekDays = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];

        public static readonly IReadOnlyList<FeatureEntry> Features =
        [
            new(2, "Organization"), new(3, "Employees"), new(4, "Requests"), new(5, "Leave"), new(6, "Offboarding"),
            new(7, "Dashboard"), new(8, "Attendance"), new(9, "Timesheets"), new(10, "PayrollSetup"), new(11, "Payroll"),
            new(12, "Performance"), new(13, "Recruitment"), new(14, "SmartReports"), new(15, "DoneIntegration"),
        ];

        public static readonly IReadOnlyList<SettingEntry> All =
        [
            new(SettingKeys.Country, SettingSections.General, SettingType.Choice, Countries.Egypt, Countries.Saudi, Countries.All, IsReadOnly: true),
            new(SettingKeys.Currency, SettingSections.General, SettingType.Currency, "EGP", "SAR"),
            new(SettingKeys.WeeklyOffDays, SettingSections.General, SettingType.MultiChoice, FridayAndSaturday, FridayAndSaturday, WeekDays),
            new(SettingKeys.DefaultLanguage, SettingSections.General, SettingType.Choice, "ar", "ar", ["ar", "en"]),
            new(SettingKeys.ShowHijriDates, SettingSections.General, SettingType.Boolean, "false", "true"),
            new(SettingKeys.EmployeeCodePattern, SettingSections.General, SettingType.CodePattern, "EMP-{0000}", "EMP-{0000}"),
            new(SettingKeys.TaskCoverage, SettingSections.General, SettingType.Choice, "WarnOnly", "WarnOnly", ["WarnOnly", "ReasonRequired", "OwnerRequired"]),
            new(SettingKeys.DocumentExpiryDays, SettingSections.Alerts, SettingType.Integer, "30", "30", Min: 1, Max: 365),
            new(SettingKeys.ContractExpiryDays, SettingSections.Alerts, SettingType.Integer, "30", "30", Min: 1, Max: 365),
            new(SettingKeys.ProbationEndDays, SettingSections.Alerts, SettingType.Integer, "14", "14", Min: 1, Max: 180),
            new(SettingKeys.MandatoryNotificationGroups, SettingSections.Alerts, SettingType.MultiChoice,
                MandatoryGroups, MandatoryGroups, NotificationGroupKeys.All),
            new(SettingKeys.RetentionYears, SettingSections.Retention, SettingType.Integer, "5", "5", Min: 1, Max: 50),
            new(SettingKeys.RetentionAction, SettingSections.Retention, SettingType.Choice, "Archive", "Archive", ["Archive", "Anonymize"]),
            .. Features.Select(feature => new SettingEntry(feature.SettingKey, SettingSections.Features, SettingType.Boolean,
                FeatureStartsOn(feature), FeatureStartsOn(feature))),
        ];

        private const string MandatoryGroups = NotificationGroupKeys.AwaitingDecision + "," + NotificationGroupKeys.EscalationAndDelegation;

        public static SettingEntry? Find(string key) =>
            All.FirstOrDefault(entry => entry.Key.Equals(key, StringComparison.OrdinalIgnoreCase));

        /// <summary>The Done integration starts off: it needs its connection set up first (phase 15).</summary>
        private static string FeatureStartsOn(FeatureEntry feature) => feature.Key == "DoneIntegration" ? "false" : "true";
    }
}
