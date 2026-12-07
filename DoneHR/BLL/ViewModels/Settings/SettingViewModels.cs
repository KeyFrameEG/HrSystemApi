namespace BLL.ViewModels.Settings
{
    /// <summary>Country (EG or SA) limits the country settings of the section to that country; without it they come once per country.</summary>
    public class GetSettingsVM
    {
        public string Section { get; set; } = string.Empty;
        public string? Country { get; set; }
    }

    public class SettingVM
    {
        public string Key { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Section { get; set; } = string.Empty;

        /// <summary>System (one value for the installation) or Country (one value per country).</summary>
        public string Scope { get; set; } = string.Empty;

        /// <summary>The country of this value for a country setting; null for a system setting.</summary>
        public string? Country { get; set; }

        /// <summary>Text, Integer, Boolean, Choice, MultiChoice, Currency, CodePattern.</summary>
        public string Type { get; set; } = string.Empty;

        public List<SettingOptionVM>? Options { get; set; }
        public int? Min { get; set; }
        public int? Max { get; set; }

        public string Value { get; set; } = string.Empty;

        /// <summary>Null for the value the installation started with.</summary>
        public DateOnly? EffectiveFrom { get; set; }

        public string? ChangedBy { get; set; }
        public DateTime? ChangedAt { get; set; }

        /// <summary>A saved value that starts on a later day, or null.</summary>
        public string? ScheduledValue { get; set; }
        public DateOnly? ScheduledFrom { get; set; }
    }

    public class SettingOptionVM
    {
        public string Value { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>The same body for PreviewChanges and SaveSettings.</summary>
    public class SaveSettingsVM
    {
        public List<SettingValueVM> Settings { get; set; } = [];

        /// <summary>The day the new values start; today (UTC) when not sent. Never before today.</summary>
        public DateOnly? EffectiveFrom { get; set; }
    }

    /// <summary>Country is required for a country setting and refused for a system setting.</summary>
    public class SettingValueVM
    {
        public string Key { get; set; } = string.Empty;
        public string? Country { get; set; }
        public string Value { get; set; } = string.Empty;
    }

    public class SettingChangeVM
    {
        public string Key { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Section { get; set; } = string.Empty;
        public string? Country { get; set; }
        public string OldValue { get; set; } = string.Empty;
        public string NewValue { get; set; } = string.Empty;
        public DateOnly EffectiveFrom { get; set; }
    }

    /// <summary>A supported country with its country settings in force (tab "الشركات والدول").</summary>
    public class CountryVM
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public List<SettingVM> Settings { get; set; } = [];
    }

    public class FeatureVM
    {
        public int Phase { get; set; }
        public string Key { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool IsEnabled { get; set; }
    }
}
