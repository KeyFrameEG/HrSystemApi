using System.Text.Json.Serialization;

namespace Helper
{
    public class RequestResponse : RequestResponse<object>
    {
        public RequestResponse()
        {
        }

        public RequestResponse(bool isDone)
            : base(isDone)
        {
        }
    }

    public class RequestResponse<T>
    {
        public RequestResponse()
        {
        }

        public RequestResponse(bool isDone)
        {
            IsDone = isDone;
        }

        public bool IsDone { get; set; }
        public string? Message { get; set; }
        public T? Data { get; set; }
        public int OutId { get; set; }
        public int? TotalCount { get; set; }
        public int StatusCode { get; set; }

        /// <summary>Validation errors keyed by field name; absent when the request is valid.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IDictionary<string, string[]>? Errors { get; set; }
    }
}
