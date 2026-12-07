using API.Infrastructure;
using Helper;
using Helper.Enums;
using Helper.Exceptions;
using Helper.Resources;
using Microsoft.Extensions.Localization;

namespace API.Middleware
{
    /// <summary>
    /// Turns every exception into the envelope with a localized message. A refusal (AppException)
    /// keeps its status: 401 not signed in, 403 no permission, 404 not found, 400 invalid input, 409 business conflict. Anything else is
    /// logged with its detail and answered 500 with the general message only. 401 refusals
    /// (wrong credentials, ended session) are logged without the exception.
    /// </summary>
    public class ErrorHandlerMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ErrorHandlerMiddleware> _logger;

        public ErrorHandlerMiddleware(RequestDelegate next, ILogger<ErrorHandlerMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task Invoke(HttpContext context, IStringLocalizer<SharedResource> localizer)
        {
            try
            {
                await _next(context);
            }
            catch (Exception exception)
            {
                if (context.Response.HasStarted)
                {
                    _logger.LogError(exception, "Exception after the response started on {Method} {Path}", context.Request.Method, context.Request.Path);
                    throw;
                }

                var (httpStatus, response) = BuildResponse(exception, localizer);
                if (httpStatus == StatusCodes.Status500InternalServerError)
                    _logger.LogError(exception, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
                else if (exception is NotAuthenticatedException notAuthenticated)
                    _logger.LogInformation("Request refused ({StatusCode}, {MessageKey}) on {Method} {Path}", response.StatusCode, notAuthenticated.MessageKey, context.Request.Method, context.Request.Path);
                else
                    _logger.LogWarning(exception, "Request refused ({StatusCode}) on {Method} {Path}", response.StatusCode, context.Request.Method, context.Request.Path);

                context.Response.Clear();
                context.Response.StatusCode = httpStatus;
                await context.Response.WriteAsJsonAsync(response);
            }
        }

        private static (int HttpStatus, RequestResponse Response) BuildResponse(Exception exception, IStringLocalizer<SharedResource> localizer) =>
            exception switch
            {
                InputValidationException e => (StatusCodes.Status400BadRequest, ErrorResponses.ValidationFailed(localizer, e.Errors, e.MessageKey)),
                NotAuthenticatedException e => (StatusCodes.Status401Unauthorized, ErrorResponses.Failed(localizer, e.StatusCode, e.MessageKey)),
                ForbiddenException e => (StatusCodes.Status403Forbidden, ErrorResponses.Failed(localizer, e.StatusCode)),
                NotFoundException e => (StatusCodes.Status404NotFound, ErrorResponses.Failed(localizer, e.StatusCode, e.MessageKey)),
                ConflictException e => (StatusCodes.Status409Conflict, ErrorResponses.Failed(localizer, e.StatusCode, e.MessageKey)),
                _ => (StatusCodes.Status500InternalServerError, ErrorResponses.Failed(localizer, CustomErrorStatusCode.InternalServerError)),
            };
    }
}
