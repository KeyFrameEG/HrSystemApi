using System.Globalization;
using System.Text.RegularExpressions;
using DAL.Seeder;

namespace BLL.Infrastructure.Settings
{
    /// <summary>
    /// Checks a value sent for a setting and writes it in its one stored form (true/false, an option's own
    /// spelling, several options in the catalog's order, an upper-case currency), so the same choice never
    /// looks like a change.
    /// </summary>
    public static partial class SettingValues
    {
        private const int MaxTextLength = 500;

        /// <summary>The stored form, or null when the value is not valid for the setting.</summary>
        public static string? Normalize(SettingEntry entry, string value)
        {
            var trimmed = value.Trim();
            return entry.Type switch
            {
                SettingType.Integer => int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)
                    && number >= entry.Min && number <= entry.Max ? number.ToString(CultureInfo.InvariantCulture) : null,
                SettingType.Boolean => bool.TryParse(trimmed, out var flag) ? (flag ? "true" : "false") : null,
                SettingType.Choice => MatchOption(entry, trimmed),
                SettingType.MultiChoice => NormalizeMany(entry, trimmed),
                SettingType.Currency => CurrencyPattern().IsMatch(trimmed) ? trimmed.ToUpperInvariant() : null,
                SettingType.CodePattern => CodePattern().IsMatch(trimmed) ? trimmed : null,
                _ => trimmed.Length is > 0 and <= MaxTextLength ? trimmed : null,
            };
        }

        private static string? MatchOption(SettingEntry entry, string value) =>
            entry.Options!.FirstOrDefault(option => option.Equals(value, StringComparison.OrdinalIgnoreCase));

        /// <summary>Repeats are dropped; no option at all is allowed (no off days, no mandatory group).</summary>
        private static string? NormalizeMany(SettingEntry entry, string value)
        {
            var chosen = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(part => MatchOption(entry, part))
                .ToList();
            if (chosen.Contains(null))
                return null;
            return string.Join(",", entry.Options!.Where(chosen.Contains));
        }

        [GeneratedRegex("^[A-Za-z]{3}$")]
        private static partial Regex CurrencyPattern();

        /// <summary>Up to 30 characters with one number placeholder of zeros: "EMP-{0000}", "{00000}".</summary>
        [GeneratedRegex(@"^(?=.{3,30}$)[A-Za-z0-9\-_/]*\{0+\}[A-Za-z0-9\-_/]*$")]
        private static partial Regex CodePattern();
    }
}
