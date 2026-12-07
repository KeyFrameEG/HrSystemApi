namespace DAL.Entities.Settings
{
    /// <summary>
    /// One value of one company setting from a date on. A change adds a row and never edits one, so the
    /// history stays: the value in force on a day is the row with the latest EffectiveFrom up to that day
    /// (the latest saved on the same day wins). CreatedBy and CreatedAt say who changed it and when.
    /// </summary>
    public class HrSetting : BaseEntity
    {
        public string Key { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public DateOnly EffectiveFrom { get; set; }
    }
}
