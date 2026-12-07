using DAL.Entities.Lookups;
using DAL.Entities.Settings;
using Helper.Lookups;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DAL.Seeder
{
    /// <summary>
    /// A new installation (no country stored yet) gets the template of the configured country once: its
    /// banks in the Bank list and the starting value of every setting. On later starts only a setting
    /// added to SettingCatalog since is added, with the starting value of the stored country; values HR
    /// changed are never touched. Starting values apply from the beginning (EffectiveFrom is the minimum
    /// date), so a calculation for any past day finds them.
    /// </summary>
    public class SettingSeeder
    {
        private readonly Context _context;
        private readonly ILogger _logger;

        public SettingSeeder(Context context, ILogger logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task SeedAsync(string? configuredCountry)
        {
            var country = await StoredCountryAsync();
            if (country == null)
            {
                country = NewInstallationCountry(configuredCountry);
                await AddBanksAsync(country);
                _logger.LogInformation("Applied the {Country} template.", country);
            }
            else if (configuredCountry != null && !configuredCountry.Equals(country, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("Company:Country is {Configured}, but this installation was set up for {Stored}; the stored country is kept.", configuredCountry, country);
            }

            var storedKeys = await _context.HrSettings.Select(s => s.Key).Distinct().ToListAsync();
            var missing = SettingCatalog.All.Where(entry => !storedKeys.Contains(entry.Key, StringComparer.OrdinalIgnoreCase)).ToList();
            _context.HrSettings.AddRange(missing.Select(entry => new HrSetting
            {
                Key = entry.Key,
                Value = entry.StartingValue(country),
                EffectiveFrom = DateOnly.MinValue,
            }));
            await _context.SaveChangesAsync();
            if (missing.Count > 0)
                _logger.LogInformation("Seeded {Count} setting(s).", missing.Count);
        }

        private Task<string?> StoredCountryAsync() =>
            _context.HrSettings.Where(s => s.Key == SettingKeys.Country).Select(s => s.Value).FirstOrDefaultAsync();

        private static string NewInstallationCountry(string? configuredCountry)
        {
            var country = Countries.All.FirstOrDefault(c => c.Equals(configuredCountry?.Trim(), StringComparison.OrdinalIgnoreCase));
            return country ?? throw new InvalidOperationException(
                $"'{CompanyOptions.Section}:Country' must be {string.Join(" or ", Countries.All)} to set up a new installation (it is '{configuredCountry}').");
        }

        /// <summary>A bank already in the list under either name is left as it is.</summary>
        private async Task AddBanksAsync(string country)
        {
            var bankList = await _context.LookupCategories.AsTracking().Include(c => c.Values)
                .SingleAsync(c => c.SystemKey == LookupCategoryKeys.Bank);
            var sortOrder = bankList.Values.Select(v => v.SortOrder).DefaultIfEmpty(0).Max();
            foreach (var bank in CountryTemplates.Banks(country))
            {
                var exists = bankList.Values.Any(v => v.NameAr.Equals(bank.NameAr, StringComparison.OrdinalIgnoreCase)
                    || v.NameEn.Equals(bank.NameEn, StringComparison.OrdinalIgnoreCase));
                if (!exists)
                    bankList.Values.Add(new Lookup { NameAr = bank.NameAr, NameEn = bank.NameEn, SortOrder = ++sortOrder });
            }
        }
    }
}
