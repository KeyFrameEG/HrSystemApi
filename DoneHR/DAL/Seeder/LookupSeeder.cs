using DAL.Entities.Lookups;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DAL.Seeder
{
    /// <summary>
    /// Adds what LookupCatalog has and the database does not. A missing category is created with all its
    /// values, so a starting value is seeded once: one the admin later renames or deactivates is left alone.
    /// In an existing category only missing system values are added, at the end of the list; a value made
    /// on screen with the same name becomes that system value instead. Category names follow the catalog;
    /// the names of values do not, because the admin may rename them.
    /// </summary>
    public class LookupSeeder
    {
        private readonly Context _context;
        private readonly ILogger _logger;

        public LookupSeeder(Context context, ILogger logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task SeedAsync()
        {
            var existing = await _context.LookupCategories.AsTracking().Include(c => c.Values).ToDictionaryAsync(c => c.SystemKey!);
            var addedValues = 0;
            var sortOrder = 0;
            foreach (var entry in LookupCatalog.Categories)
            {
                if (existing.TryGetValue(entry.Key, out var category))
                {
                    addedValues += AddMissingSystemValues(category, entry);
                }
                else
                {
                    category = new LookupCategory { SystemKey = entry.Key, IsSystem = true };
                    category.Values.AddRange(entry.Values.Select((value, index) => NewValue(value, index + 1)));
                    _context.LookupCategories.Add(category);
                    addedValues += entry.Values.Length;
                }

                category.NameAr = entry.NameAr;
                category.NameEn = entry.NameEn;
                category.AllowsCustomValues = entry.AllowsCustomValues;
                category.SortOrder = ++sortOrder;
            }

            await _context.SaveChangesAsync();
            if (addedValues > 0)
                _logger.LogInformation("Seeded {Count} lookup value(s).", addedValues);
        }

        private static int AddMissingSystemValues(LookupCategory category, LookupCategoryEntry entry)
        {
            var missing = entry.Values
                .Where(value => value.Key != null && category.Values.All(l => l.SystemKey != value.Key))
                .ToList();
            foreach (var value in missing)
            {
                var sameName = category.Values.FirstOrDefault(l => l.SystemKey == null && HasSameName(l, value));
                if (sameName == null)
                {
                    category.Values.Add(NewValue(value, category.Values.Select(l => l.SortOrder).DefaultIfEmpty().Max() + 1));
                    continue;
                }

                sameName.SystemKey = value.Key;
                sameName.IsSystem = true;
                sameName.IsActive = true;
            }

            return missing.Count;
        }

        private static bool HasSameName(Lookup lookup, LookupValueEntry value) =>
            string.Equals(lookup.NameAr, value.NameAr, StringComparison.OrdinalIgnoreCase)
            || string.Equals(lookup.NameEn, value.NameEn, StringComparison.OrdinalIgnoreCase);

        private static Lookup NewValue(LookupValueEntry value, int sortOrder) => new()
        {
            NameAr = value.NameAr,
            NameEn = value.NameEn,
            SystemKey = value.Key,
            IsSystem = value.Key != null,
            IsActive = true,
            SortOrder = sortOrder,
        };
    }
}
