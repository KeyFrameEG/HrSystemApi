using System.Globalization;
using BLL.Infrastructure.Settings;
using DAL.Seeder;
using Helper;
using Helper.Exceptions;
using Helper.Resources;
using Microsoft.Extensions.Localization;

namespace BLL.Infrastructure.Organization
{
    /// <summary>The two names of an organization record, trimmed; a name left empty is null.</summary>
    public sealed record BilingualName(string? NameAr, string? NameEn);

    /// <summary>
    /// The name rule of the organization records (company, sectors, departments, positions, grades,
    /// locations): both names when the setting General.RequireNamesInBothLanguages is on, otherwise
    /// one of them is enough and the screens show the other in its place.
    /// </summary>
    public interface IOrgNames : IScopedService
    {
        /// <summary>The trimmed names, or 400 with the error under the missing name's field.</summary>
        Task<BilingualName> CheckAsync(string? nameAr, string? nameEn);
    }

    public class OrgNames : IOrgNames
    {
        private const string NameArField = "nameAr";
        private const string NameEnField = "nameEn";

        private readonly IHrSettings _settings;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public OrgNames(IHrSettings settings, IStringLocalizer<SharedResource> localizer)
        {
            _settings = settings;
            _localizer = localizer;
        }

        public async Task<BilingualName> CheckAsync(string? nameAr, string? nameEn)
        {
            var names = new BilingualName(TrimToNull(nameAr), TrimToNull(nameEn));
            var errors = new Dictionary<string, string[]>();

            if (await _settings.GetBoolAsync(SettingKeys.RequireNamesInBothLanguages))
            {
                if (names.NameAr == null)
                    errors[NameArField] = [_localizer["FieldRequired"]];
                if (names.NameEn == null)
                    errors[NameEnField] = [_localizer["FieldRequired"]];
            }
            else if (names.NameAr == null && names.NameEn == null)
            {
                errors[NameArField] = [_localizer["NameRequiredInOneLanguage"]];
                errors[NameEnField] = [_localizer["NameRequiredInOneLanguage"]];
            }

            if (errors.Count > 0)
                throw new InputValidationException(errors);
            return names;
        }

        public static string? TrimToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        /// <summary>Lists show the name of the request language, or the other name when that one is empty.</summary>
        public static bool IsArabicRequest() => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
    }
}
