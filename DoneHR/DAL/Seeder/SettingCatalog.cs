using Helper.Notifications;

namespace DAL.Seeder
{
    /// <summary>The countries the system supports. Each branch is in one of them, and its employees follow that country's settings.</summary>
    public static class Countries
    {
        public const string Egypt = "EG";
        public const string Saudi = "SA";

        public static readonly string[] All = [Egypt, Saudi];

        /// <summary>The supported code written as stored ("sa" is "SA"), or null.</summary>
        public static string? Find(string? code) =>
            All.FirstOrDefault(country => country.Equals(code?.Trim(), StringComparison.OrdinalIgnoreCase));

        /// <summary>The IANA time zone a branch of the country gets when none is chosen.</summary>
        public static string TimeZoneOf(string country) => country switch
        {
            Egypt => "Africa/Cairo",
            Saudi => "Asia/Riyadh",
            _ => throw new ArgumentOutOfRangeException(nameof(country), country, null),
        };
    }

    public static class TimeZones
    {
        /// <summary>
        /// The IANA id without surrounding spaces, or null for an unknown id or a Windows one ("Egypt
        /// Standard Time"), which other systems cannot read. The letter case must match ("Africa/Cairo"):
        /// IANA ids are case sensitive, and on Windows a lookup in another case succeeds only when the
        /// zone is already cached, so accepting it would depend on earlier requests.
        /// </summary>
        public static string? Find(string? id)
        {
            var trimmed = id?.Trim();
            return !string.IsNullOrEmpty(trimmed) && TimeZoneInfo.TryFindSystemTimeZoneById(trimmed, out var zone)
                && zone.HasIanaId && zone.Id == trimmed
                ? trimmed
                : null;
        }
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

    /// <summary>
    /// A system setting has one value for the whole installation; a country setting has one value per
    /// supported country, and an employee follows the value of their branch's country.
    /// </summary>
    /// <param name="Value">The starting value of a system setting, or Egypt's for a country setting.</param>
    /// <param name="SaudiValue">Saudi Arabia's starting value; set for a country setting only.</param>
    public sealed record SettingEntry(
        string Key,
        string Section,
        SettingType Type,
        string Value,
        string? SaudiValue = null,
        string[]? Options = null,
        int Min = 0,
        int Max = int.MaxValue)
    {
        public bool PerCountry => SaudiValue != null;

        /// <summary>The country a row of this setting is stored for: null for a system setting.</summary>
        public string?[] StoredCountries => PerCountry ? [.. Countries.All] : [null];

        public string StartingValue(string? country) => country == Countries.Saudi && SaudiValue != null ? SaudiValue : Value;
    }

    /// <summary>A phase that can be switched off for an installation; its setting is "Features.{Key}".</summary>
    public sealed record FeatureEntry(int Phase, string Key)
    {
        public string SettingKey => "Features." + Key;
    }

    /// <summary>The create-employee fields HR can make required (Hiring.RequiredFields); the others are always required or always optional.</summary>
    public static class HiringFields
    {
        public const string Phone = "Phone";
        public const string LineManager = "LineManager";
        public const string EmploymentType = "EmploymentType";
        public const string CostCenter = "CostCenter";
        public const string FirstContract = "FirstContract";

        public static readonly string[] All = [Phone, LineManager, EmploymentType, CostCenter, FirstContract];
    }

    public static class SettingKeys
    {
        public const string Currency = "General.Currency";
        public const string WeeklyOffDays = "General.WeeklyOffDays";
        public const string DefaultLanguage = "General.DefaultLanguage";
        public const string ShowHijriDates = "General.ShowHijriDates";
        public const string EmployeeCodePattern = "General.EmployeeCodePattern";
        public const string RequireNamesInBothLanguages = "General.RequireNamesInBothLanguages";
        public const string TaskCoverage = "Leave.TaskCoverage";
        public const string HeadcountOverflow = "Org.HeadcountOverflow";
        public const string HiringRequiredFields = "Hiring.RequiredFields";
        public const string HiringAllowDrafts = "Hiring.AllowDrafts";
        public const string ProbationDays = "Hiring.ProbationDays";
        public const string NationalIdLength = "Identity.NationalIdLength";
        public const string ResidencePermitLength = "Identity.ResidencePermitLength";
        public const string ImportMaxRows = "Import.MaxRows";
        public const string DocumentExpiryDays = "Alerts.DocumentExpiryDays";
        public const string ContractExpiryDays = "Alerts.ContractExpiryDays";
        public const string ProbationEndDays = "Alerts.ProbationEndDays";
        public const string MandatoryNotificationGroups = "Alerts.MandatoryNotificationGroups";
        public const string RetentionYears = "Retention.YearsAfterLeaving";
        public const string RetentionAction = "Retention.Action";
    }

    /// <summary>
    /// Every setting with its starting values (plan section 2.9): system settings and country settings.
    /// The seeder adds each setting once, for every country when it is a country setting; after that HR
    /// edits the values. A setting added here later is added to existing installations the same way.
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
            new(SettingKeys.Currency, SettingSections.General, SettingType.Currency, "USD"),
            new(SettingKeys.WeeklyOffDays, SettingSections.General, SettingType.MultiChoice, FridayAndSaturday, FridayAndSaturday, WeekDays),
            new(SettingKeys.DefaultLanguage, SettingSections.General, SettingType.Choice, "ar", Options: ["ar", "en"]),
            new(SettingKeys.ShowHijriDates, SettingSections.General, SettingType.Boolean, "false"),
            new(SettingKeys.EmployeeCodePattern, SettingSections.General, SettingType.CodePattern, "EMP-{0000}"),
            new(SettingKeys.RequireNamesInBothLanguages, SettingSections.General, SettingType.Boolean, "true"),
            new(SettingKeys.TaskCoverage, SettingSections.General, SettingType.Choice, "WarnOnly", Options: ["WarnOnly", "ReasonRequired", "OwnerRequired"]),
            new(SettingKeys.HeadcountOverflow, SettingSections.General, SettingType.Choice, "Warn", Options: ["Warn", "Block"]),
            new(SettingKeys.HiringRequiredFields, SettingSections.General, SettingType.MultiChoice, "LineManager,EmploymentType", Options: HiringFields.All),
            new(SettingKeys.HiringAllowDrafts, SettingSections.General, SettingType.Boolean, "true"),
            new(SettingKeys.ProbationDays, SettingSections.General, SettingType.Integer, "90", "90", Min: 1, Max: 180),
            new(SettingKeys.NationalIdLength, SettingSections.General, SettingType.Integer, "14", "10", Min: 0, Max: 30),
            new(SettingKeys.ResidencePermitLength, SettingSections.General, SettingType.Integer, "0", "10", Min: 0, Max: 30),
            new(SettingKeys.ImportMaxRows, SettingSections.General, SettingType.Integer, "300", Min: 10, Max: 1000),
            new(SettingKeys.DocumentExpiryDays, SettingSections.Alerts, SettingType.Integer, "30", Min: 1, Max: 365),
            new(SettingKeys.ContractExpiryDays, SettingSections.Alerts, SettingType.Integer, "30", Min: 1, Max: 365),
            new(SettingKeys.ProbationEndDays, SettingSections.Alerts, SettingType.Integer, "14", Min: 1, Max: 180),
            new(SettingKeys.MandatoryNotificationGroups, SettingSections.Alerts, SettingType.MultiChoice, MandatoryGroups, Options: NotificationGroupKeys.All),
            new(SettingKeys.RetentionYears, SettingSections.Retention, SettingType.Integer, "5", Min: 1, Max: 50),
            new(SettingKeys.RetentionAction, SettingSections.Retention, SettingType.Choice, "Archive", Options: ["Archive", "Anonymize"]),
            .. Features.Select(feature => new SettingEntry(feature.SettingKey, SettingSections.Features, SettingType.Boolean, FeatureStartsOn(feature))),
        ];

        private const string MandatoryGroups = NotificationGroupKeys.AwaitingDecision + "," + NotificationGroupKeys.EscalationAndDelegation;

        public static SettingEntry? Find(string key) =>
            All.FirstOrDefault(entry => entry.Key.Equals(key, StringComparison.OrdinalIgnoreCase));

        /// <summary>The Done integration starts off: it needs its connection set up first (phase 15).</summary>
        private static string FeatureStartsOn(FeatureEntry feature) => feature.Key == "DoneIntegration" ? "false" : "true";
    }
}
