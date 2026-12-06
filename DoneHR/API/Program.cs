using API.Filters;
using API.Infrastructure;
using API.Middleware;
using API.Services;
using BLL.Infrastructure;
using BLL.Infrastructure.AutoMapper;
using DAL;
using FluentValidation;
using Helper;
using Helper.Resources;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

var builder = WebApplication.CreateBuilder(args);

// The connection string comes from user secrets locally and from the host's configuration on a server.
var connectionString = builder.Configuration.GetConnectionString("HrDb")
    ?? throw new InvalidOperationException("Connection string 'HrDb' is not configured.");

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddDbContext<Context>(options => options
    .UseSqlServer(connectionString)
    .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking));

builder.Services.AddLocalization();
builder.Services.AddConventionalServices();
builder.Services.AddAutoMapper(typeof(AutoMapperProfile).Assembly);
builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);

builder.Services
    .AddControllers(options => options.Filters.Add<ValidationFilter>())
    .ConfigureApiBehaviorOptions(options =>
    {
        // Model binding errors (malformed JSON, wrong types) answer with the envelope too.
        options.InvalidModelStateResponseFactory = context =>
        {
            var localizer = context.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();
            var bodyParameterNames = context.ActionDescriptor.Parameters
                .Where(p => p.BindingInfo?.BindingSource == BindingSource.Body)
                .Select(p => p.Name);
            var errors = ErrorResponses.BindingErrors(context.ModelState, bodyParameterNames, localizer);
            return new BadRequestObjectResult(ErrorResponses.ValidationFailed(localizer, errors));
        };
    });

var app = builder.Build();

var localization = new RequestLocalizationOptions()
    .SetDefaultCulture(AcceptLanguageCultureProvider.Arabic)
    .AddSupportedCultures(AcceptLanguageCultureProvider.Arabic, AcceptLanguageCultureProvider.English)
    .AddSupportedUICultures(AcceptLanguageCultureProvider.Arabic, AcceptLanguageCultureProvider.English);
localization.RequestCultureProviders = new List<IRequestCultureProvider> { new AcceptLanguageCultureProvider() };
app.UseRequestLocalization(localization);

app.UseMiddleware<ErrorHandlerMiddleware>();

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
