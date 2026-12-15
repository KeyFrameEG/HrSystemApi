using BLL.MangmentOpreation;
using DAL.Seeder;
using Helper;
using Microsoft.EntityFrameworkCore;

namespace BLL.Infrastructure.Settings
{
    /// <summary>The settings in force, for the parts that follow them (alert days, phase flags, weekly off days, ...).</summary>
    public interface IHrSettings : IScopedService
    {
        /// <summary>The value of a system setting in force on asOf (today, UTC, by default).</summary>
        Task<string> GetAsync(string key, DateOnly? asOf = null);

        /// <summary>The value of a country setting for one country (a code of Countries) in force on asOf.</summary>
        Task<string> GetForCountryAsync(string key, string country, DateOnly? asOf = null);

        /// <summary>A several-values system setting as its values; empty when none is chosen.</summary>
        Task<IReadOnlyList<string>> GetListAsync(string key);

        /// <summary>A yes/no system setting in force today.</summary>
        Task<bool> GetBoolAsync(string key);

        /// <summary>Phase 1 and any phase without a flag are always on.</summary>
        Task<bool> IsPhaseEnabledAsync(int phase);
    }

    public class HrSettings : IHrSettings
    {
        private readonly IUnitOfWork _uow;

        public HrSettings(IUnitOfWork uow)
        {
            _uow = uow;
        }

        public static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

        public Task<string> GetAsync(string key, DateOnly? asOf = null) => ValueAsync(key, null, asOf);

        public Task<string> GetForCountryAsync(string key, string country, DateOnly? asOf = null) => ValueAsync(key, country, asOf);

        /// <summary>A system setting is read without a country and a country setting with one; anything else is a coding error.</summary>
        private async Task<string> ValueAsync(string key, string? country, DateOnly? asOf)
        {
            var entry = SettingCatalog.Find(key) ?? throw new InvalidOperationException($"Setting '{key}' is not in SettingCatalog.");
            if (entry.PerCountry != (country != null))
                throw new InvalidOperationException(entry.PerCountry
                    ? $"Setting '{key}' is a country setting; read it with GetForCountryAsync."
                    : $"Setting '{key}' is a system setting; read it with GetAsync.");

            var day = asOf ?? Today;
            return await _uow.DbContext.HrSettings
                .Where(s => s.Key == entry.Key && s.Country == country && s.EffectiveFrom <= day)
                .OrderByDescending(s => s.EffectiveFrom)
                .ThenByDescending(s => s.Id)
                .Select(s => s.Value)
                .FirstOrDefaultAsync()
                ?? throw new InvalidOperationException($"Setting '{key}' ({country ?? "system"}) has no value; the seeder adds every setting of SettingCatalog.");
        }

        public async Task<IReadOnlyList<string>> GetListAsync(string key) =>
            (await GetAsync(key)).Split(',', StringSplitOptions.RemoveEmptyEntries);

        public async Task<bool> GetBoolAsync(string key) => await GetAsync(key) == "true";

        public async Task<bool> IsPhaseEnabledAsync(int phase)
        {
            var feature = SettingCatalog.Features.FirstOrDefault(f => f.Phase == phase);
            return feature == null || await GetBoolAsync(feature.SettingKey);
        }
    }
}
