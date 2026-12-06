using API.Infrastructure;
using FluentValidation;
using Helper;
using Helper.Resources;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Localization;

namespace API.Filters
{
    /// <summary>
    /// Runs the FluentValidation validator of each action argument that has one, and answers 400
    /// with the envelope and the errors per field when any fails.
    /// </summary>
    public class ValidationFilter : IAsyncActionFilter
    {
        private readonly IServiceProvider _services;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public ValidationFilter(IServiceProvider services, IStringLocalizer<SharedResource> localizer)
        {
            _services = services;
            _localizer = localizer;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var failures = new List<FluentValidation.Results.ValidationFailure>();

            foreach (var argument in context.ActionArguments.Values)
            {
                if (argument == null)
                    continue;

                var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
                if (_services.GetService(validatorType) is not IValidator validator)
                    continue;

                var result = await validator.ValidateAsync(new ValidationContext<object>(argument), context.HttpContext.RequestAborted);
                failures.AddRange(result.Errors);
            }

            if (failures.Count == 0)
            {
                await next();
                return;
            }

            var errors = failures
                .GroupBy(f => FieldNames.ToJson(f.PropertyName))
                .ToDictionary(g => g.Key, g => g.Select(f => f.ErrorMessage).Distinct().ToArray());
            context.Result = new BadRequestObjectResult(ErrorResponses.ValidationFailed(_localizer, errors));
        }
    }
}
