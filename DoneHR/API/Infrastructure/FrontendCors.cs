namespace API.Infrastructure
{
    /// <summary>
    /// The browser origins (frontend sites) allowed to call the API, from "Cors:AllowedOrigins"
    /// (environment variable form: Cors__AllowedOrigins__0=https://hr.example.com). With none configured,
    /// no cross-origin call is allowed. Credentials stay allowed because the SignalR client negotiates with them.
    /// </summary>
    public static class FrontendCors
    {
        private const string PolicyName = "Frontend";
        private const string OriginsKey = "Cors:AllowedOrigins";

        public static IServiceCollection AddFrontendCors(this IServiceCollection services, IConfiguration configuration)
        {
            var origins = (configuration.GetSection(OriginsKey).Get<string[]>() ?? []).Select(ToOrigin).ToArray();
            services.AddCors(options => options.AddPolicy(PolicyName, policy => policy
                .WithOrigins(origins)
                .AllowCredentials()
                .AllowAnyMethod()
                .AllowAnyHeader()));
            return services;
        }

        public static IApplicationBuilder UseFrontendCors(this IApplicationBuilder app) => app.UseCors(PolicyName);

        // A wrong entry stops the start here: CORS would otherwise ignore it silently, or refuse "*"
        // with credentials only on the first request.
        private static string ToOrigin(string value)
        {
            var origin = value.Trim().TrimEnd('/');
            if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
                || uri.PathAndQuery != "/")
                throw new InvalidOperationException($"'{OriginsKey}' has '{value}', which is not a site origin such as https://hr.example.com.");
            return origin;
        }
    }
}
