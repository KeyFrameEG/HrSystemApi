using System.Text.Json;
using Helper;
using Helper.Enums;
using Helper.Resources;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Localization;

namespace API.Infrastructure
{
    /// <summary>The envelopes of refused requests, shared by the error middleware and the validation paths.</summary>
    public static class ErrorResponses
    {
        public static RequestResponse Failed(IStringLocalizer<SharedResource> localizer, CustomErrorStatusCode statusCode, string? messageKey = null) => new()
        {
            IsDone = false,
            Message = localizer[messageKey ?? statusCode.ToString()],
            StatusCode = (int)statusCode,
        };

        public static RequestResponse ValidationFailed(IStringLocalizer<SharedResource> localizer, IDictionary<string, string[]> errors, string? messageKey = null)
        {
            var response = Failed(localizer, CustomErrorStatusCode.InputValidationError, messageKey);
            response.Errors = errors;
            return response;
        }

        /// <summary>Field names as the frontend sends them: "Address.City" becomes "address.city".</summary>
        public static string FieldName(string name) =>
            string.Join('.', name.Split('.').Select(part => JsonNamingPolicy.CamelCase.ConvertName(part)));

        /// <summary>
        /// The model binding errors with our own localized messages (the framework's text is English
        /// and names internal types). A JSON path key ("$.age") becomes the field name ("age"). The
        /// entry named after a body parameter only repeats that the body failed to read, so it is
        /// kept, under "body", only when no field error explains the failure.
        /// </summary>
        public static IDictionary<string, string[]> BindingErrors(ModelStateDictionary modelState, IEnumerable<string> bodyParameterNames, IStringLocalizer<SharedResource> localizer)
        {
            var parameters = new HashSet<string>(bodyParameterNames, StringComparer.OrdinalIgnoreCase);
            var failedKeys = modelState.Where(entry => entry.Value?.Errors.Count > 0).Select(entry => entry.Key).ToList();
            var fieldKeys = failedKeys.Where(key => !parameters.Contains(key) && key.Length > 0).ToList();

            if (fieldKeys.Count == 0)
                return new Dictionary<string, string[]> { ["body"] = [localizer["RequestBodyInvalid"]] };

            var message = localizer["InvalidFieldValue"].Value;
            return fieldKeys
                .Select(key => FieldName(key.TrimStart('$').TrimStart('.')))
                .Distinct()
                .ToDictionary(field => field.Length == 0 ? "body" : field, _ => new[] { message });
        }
    }
}
