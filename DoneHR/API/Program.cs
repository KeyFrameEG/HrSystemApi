using API.Filters;
using API.Infrastructure;
using API.Middleware;
using API.Services;
using API.Hubs;
using API.Services.Files;
using API.Services.Notifications;
using BLL.Infrastructure;
using BLL.Infrastructure.Auth;
using BLL.Infrastructure.AutoMapper;
using BLL.Infrastructure.Files;
using BLL.Infrastructure.Notifications;
using DAL;
using DAL.Entities.Identity;
using DAL.Security;
using DAL.Seeder;
using FluentValidation;
using Helper;
using Helper.Auth;
using Helper.Enums;
using Helper.Resources;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("HrDb")
    ?? throw new InvalidOperationException("Connection string 'HrDb' is not configured.");

var jwtOptions = builder.Configuration.GetSection(JwtOptions.Section).Get<JwtOptions>() ?? new JwtOptions();
jwtOptions.EnsureValid();
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.Section));
builder.Services.Configure<AuthOptions>(builder.Configuration.GetSection(AuthOptions.Section));

var fileStorageOptions = builder.Configuration.GetSection(FileStorageOptions.Section).Get<FileStorageOptions>() ?? new FileStorageOptions();
fileStorageOptions.EnsureValid();
builder.Services.Configure<FileStorageOptions>(builder.Configuration.GetSection(FileStorageOptions.Section));
builder.Services.PostConfigure<FileStorageOptions>(options =>
    options.RootPath = Path.GetFullPath(options.RootPath, builder.Environment.ContentRootPath));
builder.WebHost.ConfigureKestrel(kestrel => kestrel.Limits.MaxRequestBodySize = fileStorageOptions.MaxRequestBytes);
builder.Services.Configure<FormOptions>(form => form.MultipartBodyLengthLimit = fileStorageOptions.MaxRequestBytes);

// The keys of encrypted columns live outside the database, in a folder each installation chooses and backs
// up: a database copy alone cannot be read, and losing the folder loses the encrypted values.
var keysPath = builder.Configuration["DataProtection:KeysPath"];
if (string.IsNullOrWhiteSpace(keysPath))
    throw new InvalidOperationException("'DataProtection:KeysPath' is not configured: the folder that keeps the encryption keys, outside the database.");
builder.Services.AddDataProtection()
    .SetApplicationName("DoneHR")
    .PersistKeysToFileSystem(new DirectoryInfo(Path.GetFullPath(keysPath, builder.Environment.ContentRootPath)));

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
// A failed command or save is logged by whoever handles it: the error middleware logs an unexpected one
// with its exception, and a save refused by a unique index becomes a 409. EF's own error entries would
// repeat it and add the refused value (an email, for example) to the log, so they go to Debug.
builder.Services.AddDbContext<Context>(options => options
    .UseSqlServer(connectionString)
    .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
    .ConfigureWarnings(warnings => warnings.Log(
        (RelationalEventId.CommandError, LogLevel.Debug),
        (CoreEventId.SaveChangesFailed, LogLevel.Debug))));

// Identity: users, roles and tokens only (no cookies; the API signs in with JWT). A user name has no
// "@", so the login box (user name or email) can never match two users.
builder.Services
    .AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._";
    })
    .AddRoles<ApplicationRole>()
    .AddEntityFrameworkStores<Context>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<LocalizedIdentityErrorDescriber>();
builder.Services.Configure<IdentityOptions>(builder.Configuration.GetSection("Identity"));
builder.Services.AddOptions<DataProtectionTokenProviderOptions>()
    .Configure<IOptions<AuthOptions>>((options, auth) => options.TokenLifespan = TimeSpan.FromMinutes(auth.Value.ResetTokenMinutes));
builder.Services.AddScoped<DatabaseSeeder>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(jwtOptions.SigningKeyBytes()),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            NameClaimType = HrClaimTypes.UserId,
            RoleClaimType = HrClaimTypes.Role,
            ClockSkew = TimeSpan.FromSeconds(30),
        };
        options.Events = new JwtBearerEvents
        {
            // Browsers cannot set a header on a WebSocket, so the SignalR client sends the token in the query.
            OnMessageReceived = context =>
            {
                var path = context.HttpContext.Request.Path;
                if (path.StartsWithSegments(NotificationHub.Path))
                    context.Token = context.Request.Query["access_token"];
                else if (path.StartsWithSegments(HangfireAuthorizationFilter.Path))
                    context.Token = context.Request.Query["access_token"].FirstOrDefault() ?? context.Request.Cookies[HangfireAuthorizationFilter.TokenCookie];
                return Task.CompletedTask;
            },
            // A token whose session ended, whose user was deactivated, or whose user's stamp changed
            // (roles, permissions, password) stops here and the request answers 401.
            OnTokenValidated = async context =>
            {
                var principal = context.Principal;
                var userId = principal?.FindFirst(HrClaimTypes.UserId)?.Value;
                var stampHash = principal?.FindFirst(HrClaimTypes.SecurityStamp)?.Value;
                var validator = context.HttpContext.RequestServices.GetRequiredService<ISessionValidator>();
                if (userId == null || stampHash == null
                    || !int.TryParse(principal!.FindFirst(HrClaimTypes.SessionId)?.Value, out var sessionId)
                    || !await validator.IsValidAsync(userId, sessionId, stampHash))
                {
                    context.Fail("The session has ended.");
                }
            },
            // 401 with the same envelope as every other refusal.
            OnChallenge = async context =>
            {
                context.HandleResponse();
                if (context.Response.HasStarted)
                    return;

                var localizer = context.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(ErrorResponses.Failed(localizer, CustomErrorStatusCode.NotAuthenticated));
            },
        };
    });

// Every endpoint needs a signed-in user unless it says [AllowAnonymous], and each permission key is a policy.
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    foreach (var permission in Permission.All)
        options.AddPolicy(permission, policy => policy.RequireClaim(HrClaimTypes.Permission, permission));
});
builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, PermissionResultHandler>();

builder.Services.AddLocalization();
builder.Services.AddConventionalServices();
builder.Services.AddScoped<FileAccessRules>();
builder.Services.AddScoped<PrivateFiles>();
builder.Services.AddSignalR();
builder.Services.AddBackgroundJobs(connectionString);
builder.Services.AddFrontendCors(builder.Configuration);
builder.Services.AddApiDocs();
builder.Services.AddSingleton<IUserIdProvider, HubUserIdProvider>();
builder.Services.AddScoped<INotificationPusher, SignalRNotificationPusher>();
builder.Services.AddAutoMapper(typeof(AutoMapperProfile).Assembly);
builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);

builder.Services
    .AddControllers(options =>
    {
        options.Filters.Add<PhaseFilter>();
        options.Filters.Add<ValidationFilter>();
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        // Model binding errors (malformed JSON, wrong types) answer with the envelope too. A body over the
        // request size limit cannot be read either; it gets its own message so the user knows why.
        options.InvalidModelStateResponseFactory = context =>
        {
            var localizer = context.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();
            if (context.HttpContext.Request.ContentLength > fileStorageOptions.MaxRequestBytes)
            {
                var tooLarge = new Dictionary<string, string[]> { ["body"] = [localizer["RequestTooLarge", fileStorageOptions.LargestFileMb]] };
                return new BadRequestObjectResult(ErrorResponses.ValidationFailed(localizer, tooLarge));
            }

            var bodyParameterNames = context.ActionDescriptor.Parameters
                .Where(p => p.BindingInfo?.BindingSource == BindingSource.Body)
                .Select(p => p.Name);
            var errors = ErrorResponses.BindingErrors(context.ModelState, bodyParameterNames, localizer);
            return new BadRequestObjectResult(ErrorResponses.ValidationFailed(localizer, errors));
        };
    });

var app = builder.Build();

var columnProtector = app.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector("DoneHR.EncryptedColumns");
ColumnEncryption.Configure(columnProtector.Protect, columnProtector.Unprotect);

await app.MigrateAndSeedAsync();

var localization = new RequestLocalizationOptions()
    .SetDefaultCulture(AcceptLanguageCultureProvider.Arabic)
    .AddSupportedCultures(AcceptLanguageCultureProvider.Arabic, AcceptLanguageCultureProvider.English)
    .AddSupportedUICultures(AcceptLanguageCultureProvider.Arabic, AcceptLanguageCultureProvider.English);
localization.RequestCultureProviders = new List<IRequestCultureProvider> { new AcceptLanguageCultureProvider() };
app.UseRequestLocalization(localization);

app.UseMiddleware<ErrorHandlerMiddleware>();

app.UseHttpsRedirection();

app.UseFrontendCors();
app.UseApiDocs();

app.UseAuthentication();
app.UseAuthorization();

app.UseBackgroundJobs();

app.MapControllers();
app.MapHub<NotificationHub>(NotificationHub.Path);

app.Run();
