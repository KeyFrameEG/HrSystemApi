using Microsoft.OpenApi.Models;

namespace API.Infrastructure
{
    /// <summary>
    /// Swagger UI at /swagger with a JWT "Authorize" button. It is on in Development, and elsewhere only
    /// when "Swagger:Enabled" is true; while it is on, the site root opens it.
    /// </summary>
    public static class ApiDocs
    {
        private const string BearerScheme = "Bearer";

        public static IServiceCollection AddApiDocs(this IServiceCollection services) =>
            services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo { Title = "DoneHR API", Version = "v1" });
                options.AddSecurityDefinition(BearerScheme, new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "The accessToken from api/Auth/Login.",
                });
                options.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = BearerScheme } }] = [],
                });
            });

        /// <summary>Runs before authorization: the fallback policy would otherwise answer 401 to the docs.</summary>
        public static void UseApiDocs(this WebApplication app)
        {
            if (!(app.Configuration.GetValue<bool?>("Swagger:Enabled") ?? app.Environment.IsDevelopment()))
                return;

            app.UseSwagger();
            app.UseSwaggerUI();
            app.MapGet("/", () => Results.Redirect("/swagger")).AllowAnonymous().ExcludeFromDescription();
        }
    }
}
