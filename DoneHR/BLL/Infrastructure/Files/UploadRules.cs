using Microsoft.AspNetCore.Http;

namespace BLL.Infrastructure.Files
{
    /// <summary>What an upload is for; each kind has its own extensions and size limit.</summary>
    public enum UploadKind
    {
        /// <summary>Documents, contracts, letters, request attachments, CVs: PDF, Word, Excel, or a scan.</summary>
        Document,

        /// <summary>Photos.</summary>
        Image,

        /// <summary>Excel workbooks read by an import.</summary>
        Spreadsheet,

        /// <summary>A PDF only: issued letters, made in the browser.</summary>
        Pdf,
    }

    /// <summary>
    /// One place for upload checks (pattern of Done's UploadRules). A file is refused when it is empty,
    /// when its name is too long, when a dangerous extension appears anywhere in its name ("x.exe.pdf"
    /// and "x.pdf.exe" alike), when its extension is not one of its kind, when it is over the size
    /// limit, or when its first bytes are not those of its extension (a renamed file). SVG and HTML are
    /// never accepted: served from the API's origin they could run script.
    /// </summary>
    public static class UploadRules
    {
        private const int MaxNameLength = 255;

        private static readonly HashSet<string> Dangerous = new(StringComparer.OrdinalIgnoreCase)
        {
            ".svg", ".svgz", ".html", ".htm", ".xhtml", ".shtml", ".xml", ".xsl", ".js", ".mjs", ".jsx", ".ts", ".css",
            ".exe", ".dll", ".com", ".bat", ".cmd", ".ps1", ".psm1", ".vbs", ".vbe", ".wsf", ".wsh", ".msi", ".msp", ".scr",
            ".hta", ".jar", ".sh", ".php", ".phtml", ".asp", ".aspx", ".ashx", ".asmx", ".cshtml", ".config", ".cer",
            ".swf", ".lnk", ".reg", ".cpl", ".pif", ".application", ".gadget", ".py", ".pl", ".rb",
        };

        private static readonly byte[] Pdf = "%PDF-"u8.ToArray();
        private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF];
        private static readonly byte[] Zip = [0x50, 0x4B, 0x03, 0x04];
        private static readonly byte[] OldOffice = [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];
        private static readonly byte[] Riff = "RIFF"u8.ToArray();
        private static readonly byte[] Webp = "WEBP"u8.ToArray();
        private const int WebpMarkerOffset = 8;
        private const int HeaderLength = 12;

        private sealed record FileType(string ContentType, Func<byte[], bool> HasSignature);

        private static readonly Dictionary<string, FileType> Types = new(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = new("application/pdf", header => StartsWith(header, Pdf)),
            [".png"] = new("image/png", header => StartsWith(header, Png)),
            [".jpg"] = new("image/jpeg", header => StartsWith(header, Jpeg)),
            [".jpeg"] = new("image/jpeg", header => StartsWith(header, Jpeg)),
            [".webp"] = new("image/webp", header => header.Length == HeaderLength && StartsWith(header, Riff) && StartsWith(header.AsSpan(WebpMarkerOffset), Webp)),
            [".doc"] = new("application/msword", header => StartsWith(header, OldOffice)),
            [".xls"] = new("application/vnd.ms-excel", header => StartsWith(header, OldOffice)),
            [".docx"] = new("application/vnd.openxmlformats-officedocument.wordprocessingml.document", header => StartsWith(header, Zip)),
            [".xlsx"] = new("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", header => StartsWith(header, Zip)),
        };

        private static readonly Dictionary<UploadKind, HashSet<string>> ExtensionsByKind = new()
        {
            [UploadKind.Document] = new(StringComparer.OrdinalIgnoreCase) { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".jpg", ".jpeg", ".png" },
            [UploadKind.Image] = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" },
            [UploadKind.Spreadsheet] = new(StringComparer.OrdinalIgnoreCase) { ".xlsx" },
            [UploadKind.Pdf] = new(StringComparer.OrdinalIgnoreCase) { ".pdf" },
        };

        /// <summary>Null when the file may be stored, otherwise the SharedResource key of the reason.</summary>
        public static async Task<string?> ValidateAsync(IFormFile file, UploadKind kind, long maxBytes)
        {
            if (file.Length <= 0)
                return "FileEmpty";

            var name = OriginalName(file);
            if (name.Length > MaxNameLength)
                return "FileNameTooLong";
            if (name.Split('.').Skip(1).Any(part => Dangerous.Contains("." + part.Trim())))
                return "FileTypeDangerous";

            var extension = Path.GetExtension(name);
            if (!ExtensionsByKind[kind].Contains(extension))
                return "FileTypeNotAllowed";
            if (file.Length > maxBytes)
                return "FileTooLarge";
            if (!Types[extension].HasSignature(await ReadHeaderAsync(file)))
                return "FileContentMismatch";

            return null;
        }

        /// <summary>The name without any folder part the browser sent.</summary>
        public static string OriginalName(IFormFile file) => Path.GetFileName(file.FileName.Replace('\\', '/'));

        /// <summary>Call after ValidateAsync: the type comes from the checked extension, never from the browser.</summary>
        public static string ContentType(string originalName) => Types[Path.GetExtension(originalName)].ContentType;

        /// <summary>A new random name with the checked extension in lower case; the original name is kept in the StoredFile row.</summary>
        public static string NewStoredName(string originalName) =>
            Guid.NewGuid().ToString("N") + Path.GetExtension(originalName).ToLowerInvariant();

        private static async Task<byte[]> ReadHeaderAsync(IFormFile file)
        {
            var header = new byte[HeaderLength];
            await using var stream = file.OpenReadStream();
            var read = await stream.ReadAtLeastAsync(header, HeaderLength, throwOnEndOfStream: false);
            return header[..read];
        }

        private static bool StartsWith(ReadOnlySpan<byte> header, byte[] signature) => header.StartsWith(signature);
    }
}
