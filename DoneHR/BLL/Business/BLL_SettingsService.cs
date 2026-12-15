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
    /// keeps its history; a country setting keeps one history per country. Preview and save compute the
    /// same changes: a value equal to the one in force on the start day is not a change. The currency
    /// does not change once a grade exists, because the salary bands are amounts in it.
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

        private sealed record SettingRow(int Id, string Key, string? Country, string Value, DateOnly EffectiveFrom, string? CreatedBy, DateTime CreatedAt);

        public async Task<List<SettingVM>> GetSettingsAsync(GetSettingsVM model)
        {
            var section = SettingSections.All.FirstOrDefault(s => s.Equals(model.Section.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? throw new NotFoundException();
            var country = Countries.Find(model.Country);
            string[] countries = country == null ? Countries.All : [country];

            var values = SettingCatalog.All.Where(e => e.Section == section)
                .SelectMany(entry => entry.PerCountry ? countries.Select(c => (entry, (string?)c)) : [(entry, null)]);
            return await SettingVMsAsync(values.ToList());
        }

        public async Task<List<CountryVM>> GetCountriesAsync()
        {
            var countrySettings = SettingCatalog.All.Where(e => e.PerCountry).ToList();
            var values = await SettingVMsAsync(Countries.All.SelectMany(c => countrySettings.Select(e => (e, (string?)c))).ToList());
            return Countries.All.Select(country => new CountryVM
            {
                Code = country,
                Name = _localizer["Country_" + country],
                Settings = values.Where(v => v.Country == country).ToList(),
            }).ToList();
        }

        public Task<List<SettingChangeVM>> PreviewChangesAsync(SaveSettingsVM model) => ChangesAsync(model);

        public async Task<List<SettingChangeVM>> SaveSettingsAsync(SaveSettingsVM model)
        {
            var changes = await ChangesAsync(model);
            _uow.DbContext.HrSettings.AddRange(changes.Select(change => new HrSetting
            {
                Key = change.Key,
                Country = change.Country,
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
                IsEnabled = InForce(rows, feature.SettingKey, null, today).Value == "true",
            }).ToList();
        }

        private async Task<List<SettingVM>> SettingVMsAsync(List<(SettingEntry Entry, string? Country)> values)
        {
            var rows = await RowsAsync(values.Select(v => v.Entry.Key).Distinct().ToList());
            var userIds = rows.Select(r => r.CreatedBy).OfType<string>().Distinct().ToList();
            var userNames = await _uow.DbContext.Users.Where(u => userIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.UserName);
            var today = HrSettings.Today;

            return values.Select(value =>
            {
                var (entry, country) = value;
                var current = InForce(rows, entry.Key, country, today);
                var scheduled = rows.Where(r => r.Key == entry.Key && r.Country == country && r.EffectiveFrom > today)
                    .OrderBy(r => r.EffectiveFrom).ThenByDescending(r => r.Id).FirstOrDefault();
                return new SettingVM
                {
                    Key = entry.Key,
                    Name = SettingName(entry),
                    Section = entry.Section,
                    Scope = entry.PerCountry ? "Country" : "System",
                    Country = country,
                    Type = entry.Type.ToString(),
                    Options = entry.Options?.Select(option => new SettingOptionVM { Value = option, Name = OptionName(option) }).ToList(),
                    Min = entry.Type == SettingType.Integer ? entry.Min : null,
                    Max = entry.Type == SettingType.Integer ? entry.Max : null,
                    Value = current.Value,
                    EffectiveFrom = current.EffectiveFrom == DateOnly.MinValue ? null : current.EffectiveFrom,
                    ChangedBy = current.CreatedBy == null ? null : userNames.GetValueOrDefault(current.CreatedBy),
                    ChangedAt = current.CreatedBy == null ? null : current.CreatedAt,
                    ScheduledValue = scheduled?.Value,
                    ScheduledFrom = scheduled?.EffectiveFrom,
                };
            }).ToList();
        }

        private async Task<List<SettingChangeVM>> ChangesAsync(SaveSettingsVM model)
        {
            var effectiveFrom = model.EffectiveFrom ?? HrSettings.Today;
            var chosen = ValidatedValues(model, effectiveFrom);
            var changes = new List<SettingChangeVM>();
            foreach (var ((entry, country), newValue) in chosen)
            {
                var oldValue = country == null
                    ? await _settings.GetAsync(entry.Key, effectiveFrom)
                    : await _settings.GetForCountryAsync(entry.Key, country, effectiveFrom);
                if (oldValue == newValue)
                    continue;

                changes.Add(new SettingChangeVM
                {
                    Key = entry.Key,
                    Name = SettingName(entry),
                    Section = entry.Section,
                    Country = country,
                    OldValue = oldValue,
                    NewValue = newValue,
                    EffectiveFrom = effectiveFrom,
                });
            }

            if (changes.Any(c => c.Key == SettingKeys.Currency) && await _uow.DbContext.Grades.AnyAsync())
                throw new ConflictException("CurrencyLockedByGrades");
            return changes;
        }

        /// <summary>
        /// Every error of the request at once, by field; a setting sent twice (same key and country) keeps
        /// its last value. A country setting needs a supported country and a system setting takes none.
        /// </summary>
        private Dictionary<(SettingEntry Entry, string? Country), string> ValidatedValues(SaveSettingsVM model, DateOnly effectiveFrom)
        {
            var errors = new Dictionary<string, string[]>();
            if (effectiveFrom < HrSettings.Today)
                errors["effectiveFrom"] = [_localizer["SettingEffectiveFromPast"]];

            var chosen = new Dictionary<(SettingEntry, string?), string>();
            for (var index = 0; index < model.Settings.Count; index++)
            {
                var sent = model.Settings[index];
                var entry = SettingCatalog.Find(sent.Key);
                if (entry == null)
                {
                    errors[$"settings[{index}].key"] = [_localizer["InvalidFieldValue"]];
                    continue;
                }

                var country = Countries.Find(sent.Country);
                var countryValid = entry.PerCountry ? country != null : string.IsNullOrWhiteSpace(sent.Country);
                var value = SettingValues.Normalize(entry, sent.Value);
                if (!countryValid)
                    errors[$"settings[{index}].country"] = [_localizer["InvalidFieldValue"]];
                if (value == null)
                    errors[$"settings[{index}].value"] = [_localizer["InvalidFieldValue"]];
                if (countryValid && value != null)
                    chosen[(entry, entry.PerCountry ? country : null)] = value;
            }

            if (errors.Count > 0)
                throw new InputValidationException(errors);
            return chosen;
        }

        private async Task<List<SettingRow>> RowsAsync(List<string> keys) =>
            await _uow.DbContext.HrSettings
                .Where(s => keys.Contains(s.Key))
                .Select(s => new SettingRow(s.Id, s.Key, s.Country, s.Value, s.EffectiveFrom, s.CreatedBy, s.CreatedAt))
                .ToListAsync();

        private static SettingRow InForce(List<SettingRow> rows, string key, string? country, DateOnly day) =>
            rows.Where(r => r.Key == key && r.Country == country && r.EffectiveFrom <= day)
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
