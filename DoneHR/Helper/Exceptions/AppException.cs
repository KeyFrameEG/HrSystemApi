using Helper.Enums;

namespace Helper.Exceptions
{
    /// <summary>
    /// A refusal the error middleware turns into the envelope. MessageKey is a SharedResource key;
    /// when it is null the general message of the status code is used.
    /// </summary>
    public abstract class AppException : Exception
    {
        protected AppException(CustomErrorStatusCode statusCode, string? messageKey)
            : base(messageKey ?? statusCode.ToString())
        {
            StatusCode = statusCode;
            MessageKey = messageKey;
        }

        public CustomErrorStatusCode StatusCode { get; }
        public string? MessageKey { get; }
    }

    /// <summary>The record does not exist or is outside the user's scope (HTTP 404).</summary>
    public class NotFoundException : AppException
    {
        public NotFoundException(string? messageKey = null)
            : base(CustomErrorStatusCode.NotFoundEntity, messageKey)
        {
        }
    }

    /// <summary>A business rule refused the action (HTTP 409). Details, when given, is returned as the envelope's data (for example what blocks a deactivation).</summary>
    public class ConflictException : AppException
    {
        public ConflictException(string messageKey, object? details = null)
            : base(CustomErrorStatusCode.BusinessConflict, messageKey)
        {
            Details = details;
        }

        public object? Details { get; }
    }

    /// <summary>The caller could not be signed in or their session is over (HTTP 401).</summary>
    public class NotAuthenticatedException : AppException
    {
        public NotAuthenticatedException(string? messageKey = null)
            : base(CustomErrorStatusCode.NotAuthenticated, messageKey)
        {
        }
    }

    /// <summary>The user lacks the permission a rule inside an endpoint asked for (HTTP 403, the same body as a policy refusal).</summary>
    public class ForbiddenException : AppException
    {
        public ForbiddenException()
            : base(CustomErrorStatusCode.Forbidden, null)
        {
        }
    }

    /// <summary>Invalid input found inside a service (HTTP 400), with the errors per field.</summary>
    public class InputValidationException : AppException
    {
        public InputValidationException(IDictionary<string, string[]> errors, string? messageKey = null)
            : base(CustomErrorStatusCode.InputValidationError, messageKey)
        {
            Errors = errors;
        }

        public IDictionary<string, string[]> Errors { get; }
    }
}
