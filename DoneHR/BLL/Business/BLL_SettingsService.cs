using BLL.Infrastructure.Settings;
using BLL.MangmentOpreation;
using BLL.Services;
using BLL.ViewModels.Settings;
using DAL.Entities.Settings;
using DAL.Seeder;
using Helper.Exceptions;
using Helper.Resources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace BLL.Business
{
    /// <summary>
    /// A save adds a row per changed setting with its start day and never edits one, so every value
    /// keeps its history. Preview and save compute the same changes: a value equal to the one in force on
    /// the start day is not a change. A read-only setting (the country) cannot be changed.
    /// </summary>
    public class BLL_SettingsService : ISettingsService
    {
        private readonly IUnitOfWork _uow;
        private readonly IHrSettings _settings;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public BLL_SettingsService(IUnitOfWork uow, IHrSettings settings, IStringLocalizer<SharedResource> localizer)
        {
            _uow = uow;
            _settings = settings;
            _localizer = localizer;
        }

        private sealed record SettingRow(int Id, string Key, string Value, DateOnly EffectiveFrom, string? CreatedBy, DateTime CreatedAt);

        public async Task<List<SettingVM>> GetSettingsAsync(GetSettingsVM model)
        {
            var section = SettingSections.All.FirstOrDefault(s => s.Equals(model.Section.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? throw new NotFoundException();
            var entries = SettingCatalog.All.Where(e => e.Section == section).ToList();
            var rows = await RowsAsync(entries.Select(e => e.Key).ToList());
            var userIds = rows.Select(r => r.CreatedBy).OfType<string>().Distinct().ToList();
            var userNames = await _uow.DbContext.Users.Where(u => userIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.UserName);
            var today = HrSettings.Today;

            return entries.Select(entry =>
            {
                var current = InForce(rows, entry.Key, today);
                var scheduled = rows.Where(r => r.Key == entry.Key && r.EffectiveFrom > today)
                    .OrderBy(r => r.EffectiveFrom).ThenByDescending(r => r.Id).FirstOrDefault();
                return new SettingVM
                {
                    Key = entry.Key,
                    Name = SettingName(entry),
                    Section = entry.Section,
                    Type = entry.Type.ToString(),
                    Options = entry.Options?.Select(option => new SettingOptionVM { Value = option, Name = OptionName(option) }).ToList(),
                    Min = entry.Type == SettingType.Integer ? entry.Min : null,
                    Max = entry.Type == SettingType.Integer ? entry.Max : null,
                    IsReadOnly = entry.IsReadOnly,
                    Value = current.Value,
                    EffectiveFrom = current.EffectiveFrom == DateOnly.MinValue ? null : current.EffectiveFrom,
                    ChangedBy = current.CreatedBy == null ? null : userNames.GetValueOrDefault(current.CreatedBy),
                    ChangedAt = current.CreatedBy == null ? null : current.CreatedAt,
                    ScheduledValue = scheduled?.Value,
                    ScheduledFrom = scheduled?.EffectiveFrom,
                };
            }).ToList();
        }

        public Task<List<SettingChangeVM>> PreviewChangesAsync(SaveSettingsVM model) => ChangesAsync(model);

        public async Task<List<SettingChangeVM>> SaveSettingsAsync(SaveSettingsVM model)
        {
            var changes = await ChangesAsync(model);
            _uow.DbContext.HrSettings.AddRange(changes.Select(change => new HrSetting
            {
                Key = change.Key,
                Value = change.NewValue,
                EffectiveFrom = change.EffectiveFrom,
            }));
            await _uow.SaveChangesAsync();
            return changes;
        }

        public async Task<List<FeatureVM>> GetEnabledFeaturesAsync()
        {
            var rows = await RowsAsync(SettingCatalog.Features.Select(f => f.SettingKey).ToList());
            var today = HrSettings.Today;
            return SettingCatalog.Features.Select(feature => new FeatureVM
            {
                Phase = feature.Phase,
                Key = feature.Key,
                Name = _localizer["Feature_" + feature.Key],
                IsEnabled = InForce(rows, feature.SettingKey, today).Value == "true",
            }).ToList();
        }

        private async Task<List<SettingChangeVM>> ChangesAsync(SaveSettingsVM model)
        {
            var effectiveFrom = model.EffectiveFrom ?? HrSettings.Today;
            var chosen = ValidatedValues(model, effectiveFrom);
            var changes = new List<SettingChangeVM>();
            foreach (var (entry, newValue) in chosen)
            {
                var oldValue = await _settings.GetAsync(entry.Key, effectiveFrom);
                if (oldValue == newValue)
                    continue;
                if (entry.IsReadOnly)
                    throw new ConflictException("SettingReadOnly");

                changes.Add(new SettingChangeVM
                {
                    Key = entry.Key,
                    Name = SettingName(entry),
                    Section = entry.Section,
                    OldValue = oldValue,
                    NewValue = newValue,
                    EffectiveFrom = effectiveFrom,
                });
            }

            return changes;
        }

        /// <summary>Every error of the request at once, by field; a key sent twice keeps its last value.</summary>
        private Dictionary<SettingEntry, string> ValidatedValues(SaveSettingsVM model, DateOnly effectiveFrom)
        {
            var errors = new Dictionary<string, string[]>();
            if (effectiveFrom < HrSettings.Today)
                errors["effectiveFrom"] = [_localizer["SettingEffectiveFromPast"]];

            var chosen = new Dictionary<SettingEntry, string>();
            for (var index = 0; index < model.Settings.Count; index++)
            {
                var sent = model.Settings[index];
                var entry = SettingCatalog.Find(sent.Key);
                var value = entry == null ? null : SettingValues.Normalize(entry, sent.Value);
                if (entry == null)
                    errors[$"settings[{index}].key"] = [_localizer["InvalidFieldValue"]];
                else if (value == null)
                    errors[$"settings[{index}].value"] = [_localizer["InvalidFieldValue"]];
                else
                    chosen[entry] = value;
            }

            if (errors.Count > 0)
                throw new InputValidationException(errors);
            return chosen;
        }

        private async Task<List<SettingRow>> RowsAsync(List<string> keys) =>
            await _uow.DbContext.HrSettings
                .Where(s => keys.Contains(s.Key))
                .Select(s => new SettingRow(s.Id, s.Key, s.Value, s.EffectiveFrom, s.CreatedBy, s.CreatedAt))
                .ToListAsync();

        private static SettingRow InForce(List<SettingRow> rows, string key, DateOnly day) =>
            rows.Where(r => r.Key == key && r.EffectiveFrom <= day)
                .OrderByDescending(r => r.EffectiveFrom).ThenByDescending(r => r.Id)
                .First();

        /// <summary>A phase flag is named after its phase, as in the menu.</summary>
        private string SettingName(SettingEntry entry)
        {
            var feature = SettingCatalog.Features.FirstOrDefault(f => f.SettingKey == entry.Key);
            return feature != null ? _localizer["Feature_" + feature.Key] : _localizer["Setting_" + entry.Key];
        }

        /// <summary>An option's name, or a notification group's name for the mandatory groups setting.</summary>
        private string OptionName(string option)
        {
            var name = _localizer["SettingOption_" + option];
            return name.ResourceNotFound ? _localizer["NotificationGroup_" + option] : name;
        }
    }
}
