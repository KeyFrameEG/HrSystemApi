using System.Text.Json;

namespace Helper
{
    /// <summary>The field names of the envelope's errors, as the frontend sends them: "Address.City" becomes "address.city".</summary>
    public static class FieldNames
    {
        public static string ToJson(string name) =>
            string.Join('.', name.Split('.').Select(part => JsonNamingPolicy.CamelCase.ConvertName(part)));
    }
}
