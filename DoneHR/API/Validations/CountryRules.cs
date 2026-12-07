using DAL.Seeder;
using FluentValidation;
using Helper.Resources;
using Microsoft.Extensions.Localization;

namespace API.Validations
{
    internal static class CountryRules
    {
        /// <summary>Empty, or a supported country code (EG, SA) in any letter case.</summary>
        public static IRuleBuilderOptions<T, string?> SupportedCountry<T>(this IRuleBuilder<T, string?> rule, IStringLocalizer<SharedResource> localizer) =>
            rule.Must(code => string.IsNullOrWhiteSpace(code) || Countries.Find(code) != null)
                .WithMessage(_ => localizer["InvalidFieldValue"]);
    }
}
