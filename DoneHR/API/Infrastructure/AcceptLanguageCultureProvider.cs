using Microsoft.AspNetCore.Localization;
using Microsoft.Net.Http.Headers;

namespace API.Infrastructure
{
    /// <summary>
    /// Picks the request culture from Accept-Language by language: any "en" value gives en-US and
    /// any "ar" value gives ar-EG, in the header's quality order. No match leaves the default (ar-EG).
    /// </summary>
    public class AcceptLanguageCultureProvider : RequestCultureProvider
    {
        public const string Arabic = "ar-EG";
        public const string English = "en-US";

        public override Task<ProviderCultureResult?> DetermineProviderCultureResult(HttpContext httpContext)
        {
            var languages = httpContext.Request.GetTypedHeaders().AcceptLanguage
                .OrderByDescending(l => l.Quality ?? 1)
                .Select(l => l.Value.Value ?? string.Empty);

            foreach (var language in languages)
            {
                var culture = MapLanguage(language);
                if (culture != null)
                    return Task.FromResult<ProviderCultureResult?>(new ProviderCultureResult(culture));
            }

            return NullProviderCultureResult;
        }

        private static string? MapLanguage(string language)
        {
            if (language.StartsWith("en", StringComparison.OrdinalIgnoreCase))
                return English;
            if (language.StartsWith("ar", StringComparison.OrdinalIgnoreCase))
                return Arabic;
            return null;
        }
    }
}
