using DAL.Entities.Lookups;
using DAL.Entities.Settings;
using Helper.Lookups;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DAL.Seeder
{
    /// <summary>
    /// Adds every setting of SettingCatalog that has no value yet, with its starting value: a system
    /// setting once, a country setting once for each supported country. A country is set up in the run
    /// that first gives it country settings, and its banks join the Bank list then. Values HR changed are
    /// never touched. Starting values apply from the beginning (EffectiveFrom is the minimum date), so a
    /// calculation for any past day finds them.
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

        public async Task SeedAsync()
        {
            var stored = await _context.HrSettings.Select(s => new { s.Key, s.Country }).Distinct().ToListAsync();
            var setUpCountries = stored.Select(s => s.Country).OfType<string>().ToHashSet();
            var missing = (from entry in SettingCatalog.All
                           from country in entry.StoredCountries
                           where !stored.Any(s => s.Key.Equals(entry.Key, StringComparison.OrdinalIgnoreCase) && s.Country == country)
                           select new HrSetting
                           {
                               Key = entry.Key,
                               Country = country,
                               Value = entry.StartingValue(country),
                               EffectiveFrom = DateOnly.MinValue,
                           }).ToList();

            foreach (var country in Countries.All.Where(c => !setUpCountries.Contains(c)))
            {
                await AddBanksAsync(country);
                _logger.LogInformation("Set up the {Country} settings and banks.", country);
            }

            _context.HrSettings.AddRange(missing);
            await _context.SaveChangesAsync();
            if (missing.Count > 0)
                _logger.LogInformation("Seeded {Count} setting(s).", missing.Count);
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
                    bankList.Values.Add(new Lookup { NameAr = bank.NameAr, NameEn = bank.NameEn, CountryCode = country, SortOrder = ++sortOrder });
            }
        }
    }
}
