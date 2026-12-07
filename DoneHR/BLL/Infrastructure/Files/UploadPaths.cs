namespace BLL.Infrastructure.Files
{
    /// <summary>
    /// Safe paths under the storage root (pattern of Done's UploadPaths). Every path built from a stored
    /// or requested name goes through here, so a value such as "../../appsettings.json", "C:\x", or a
    /// name with ":" or NUL never leaves the root.
    /// </summary>
    public static class UploadPaths
    {
        /// <summary>The full path of folder/fileName under root, or null when it would point outside root.</summary>
        public static string? Resolve(string root, string folder, string fileName)
        {
            if (!IsPlainRelative(folder) || !IsPlainRelative(fileName))
                return null;

            var rootFull = WithTrailingSeparator(Path.GetFullPath(root));
            var full = Path.GetFullPath(Path.Combine(rootFull, folder, fileName));
            return full.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase) ? full : null;
        }

        private static bool IsPlainRelative(string value) =>
            !string.IsNullOrWhiteSpace(value)
            && !value.Contains('\0')
            && !value.Contains(':')
            && !Path.IsPathRooted(value)
            && !value.StartsWith('/')
            && !value.StartsWith('\\');

        private static string WithTrailingSeparator(string path) =>
            Path.EndsInDirectorySeparator(path) ? path : path + Path.DirectorySeparatorChar;
    }
}
