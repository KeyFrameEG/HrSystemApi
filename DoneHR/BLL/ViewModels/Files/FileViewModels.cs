namespace BLL.ViewModels.Files
{
    public class SignUrlsVM
    {
        /// <summary>Stored file names, as other endpoints return them.</summary>
        public List<string> Names { get; set; } = [];
    }

    public class SignedUrlVM
    {
        public string Name { get; set; } = string.Empty;

        /// <summary>Null when the file does not exist or the user may not open it.</summary>
        public string? Url { get; set; }

        public DateTimeOffset? ExpiresAt { get; set; }
    }

    /// <summary>The query of a URL that SignUrls returned; nothing is typed by hand.</summary>
    public class OpenFileVM
    {
        public string? Name { get; set; }
        public string? User { get; set; }
        public long Expires { get; set; }
        public string? Signature { get; set; }
    }
}
