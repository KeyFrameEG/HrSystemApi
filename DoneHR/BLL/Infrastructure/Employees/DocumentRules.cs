using System.Text.RegularExpressions;
using BLL.Infrastructure.Settings;
using DAL.Seeder;
using Helper;
using Helper.Lookups;
using Helper.Resources;
using Microsoft.Extensions.Localization;

namespace BLL.Infrastructure.Employees
{
    /// <summary>The status of a document from its data and dates (UI/UX section 9).</summary>
    public static class DocumentStatuses
    {
        public const string Valid = "Valid";
        public const string ExpiringSoon = "ExpiringSoon";
        public const string Expired = "Expired";
        public const string MissingData = "MissingData";

        /// <summary>Expired after its expiry day, expiring soon within the alert days (the day itself included).</summary>
        public static string Of(bool missingData, DateOnly? expiryDate, DateOnly today, int alertDays)
        {
            if (missingData)
                return MissingData;
            if (expiryDate is not DateOnly expiry)
                return Valid;
            if (expiry < today)
                return Expired;
            return expiry <= today.AddDays(alertDays) ? ExpiringSoon : Valid;
        }
    }

    /// <summary>
    /// The identity documents (LookupKeys.DocumentType) and the shape of their numbers: the national id and the
    /// residence permit are digits of the length the country of the employee's branch sets (0: no set length),
    /// a passport and a work permit are letters and digits.
    /// </summary>
    public interface IIdentityNumberRules : IScopedService
    {
        /// <summary>The message of a wrong number, or null when it is right.</summary>
        Task<string?> RefusalAsync(string documentTypeKey, string number, string country);
    }

    public partial class IdentityNumberRules : IIdentityNumberRules
    {
        public static readonly string[] IdentityTypes =
        [
            LookupKeys.DocumentType.NationalId, LookupKeys.DocumentType.Passport,
            LookupKeys.DocumentType.ResidencePermit, LookupKeys.DocumentType.WorkPermit,
        ];

        private readonly IHrSettings _settings;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public IdentityNumberRules(IHrSettings settings, IStringLocalizer<SharedResource> localizer)
        {
            _settings = settings;
            _localizer = localizer;
        }

        public async Task<string?> RefusalAsync(string documentTypeKey, string number, string country)
        {
            var lengthKey = documentTypeKey switch
            {
                LookupKeys.DocumentType.NationalId => SettingKeys.NationalIdLength,
                LookupKeys.DocumentType.ResidencePermit => SettingKeys.ResidencePermitLength,
                _ => null,
            };
            var length = lengthKey == null ? 0 : int.Parse(await _settings.GetForCountryAsync(lengthKey, country));
            if (length > 0)
                return Digits().IsMatch(number) && number.Length == length ? null : _localizer["IdentityNumberDigits", length].Value;
            return LettersAndDigits().IsMatch(number) ? null : _localizer["IdentityNumberShape"].Value;
        }

        [GeneratedRegex("^[0-9]+$")]
        private static partial Regex Digits();

        [GeneratedRegex("^[A-Za-z0-9]{5,20}$")]
        private static partial Regex LettersAndDigits();
    }
}
