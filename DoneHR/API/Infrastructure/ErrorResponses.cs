using System.Text.Json;
using Helper;
using Helper.Enums;
using Helper.Resources;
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
    }
}
