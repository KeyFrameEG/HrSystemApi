namespace BLL.Infrastructure.Files
{
    /// <summary>
    /// Section "Files". RootPath is outside the web root (the API serves no static files); a relative
    /// path is taken from the API's content root. Each installation can set its own sizes.
    /// </summary>
    public class FileStorageOptions
    {
        public const string Section = "Files";
        private const long BytesPerMb = 1024 * 1024;
        private const int MaxSignedUrlMinutes = 24 * 60;
        private const int FormFieldsAllowanceMb = 1;

        public string RootPath { get; set; } = "App_Data/Files";
        public int SignedUrlMinutes { get; set; } = 30;
        public int MaxDocumentMb { get; set; } = 10;
        public int MaxImageMb { get; set; } = 5;

        public int MaxMb(UploadKind kind) => kind == UploadKind.Image ? MaxImageMb : MaxDocumentMb;

        public long MaxBytes(UploadKind kind) => MaxMb(kind) * BytesPerMb;

        public int LargestFileMb => Math.Max(MaxDocumentMb, MaxImageMb);

        /// <summary>
        /// The server's request size limit: the largest file plus room for the other form fields, so a
        /// file within its limit always reaches the upload checks, whatever sizes are configured.
        /// </summary>
        public long MaxRequestBytes => (LargestFileMb + FormFieldsAllowanceMb) * BytesPerMb;

        /// <summary>Stops the start on a value that would accept every file or sign links that never end.</summary>
        public void EnsureValid()
        {
            if (string.IsNullOrWhiteSpace(RootPath))
                throw new InvalidOperationException($"'{Section}:RootPath' is not configured.");
            if (MaxDocumentMb <= 0 || MaxImageMb <= 0)
                throw new InvalidOperationException($"'{Section}' size limits must be positive.");
            if (SignedUrlMinutes <= 0 || SignedUrlMinutes > MaxSignedUrlMinutes)
                throw new InvalidOperationException($"'{Section}:SignedUrlMinutes' must be between 1 and {MaxSignedUrlMinutes}.");
        }
    }
}
