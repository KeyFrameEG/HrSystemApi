using System.Buffers.Text;
using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using BLL.Infrastructure.Auth;
using BLL.Infrastructure.Files;
using BLL.ViewModels.Files;
using DAL;
using DAL.Entities.Files;
using Helper.Auth;
using Helper.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace API.Services.Files
{
    public sealed record OpenedFile(string Path, string ContentType, string OriginalName);

    /// <summary>
    /// Short-lived signed URLs for private files (pattern of Done's PrivateFiles), so img tags and links
    /// open a file without a token. The signature is an HMAC of the file name, the user, the expiry, and
    /// the user's security stamp, with a key derived from the JWT signing key. A link stops working when
    /// it expires, when any part of it is changed, when the user is deactivated, or when the user's
    /// stamp changes (roles, permissions, password), even before it expires.
    /// </summary>
    public class PrivateFiles
    {
        public const int MaxNamesPerCall = 200;
        private const string KeyPurpose = "hr_signed_files";

        private readonly Context _context;
        private readonly IFileStore _files;
        private readonly FileAccessRules _rules;
        private readonly FileStorageOptions _options;
        private readonly byte[] _signingKey;

        public PrivateFiles(Context context, IFileStore files, FileAccessRules rules, IOptions<FileStorageOptions> options, IOptions<JwtOptions> jwt)
        {
            _context = context;
            _files = files;
            _rules = rules;
            _options = options.Value;
            _signingKey = HMACSHA256.HashData(jwt.Value.SigningKeyBytes(), Encoding.UTF8.GetBytes(KeyPurpose));
        }

        /// <summary>
        /// One entry per requested name, in the same order. The URL is null for a name that does not
        /// exist and for a file the user may not open: the two look the same on purpose.
        /// </summary>
        public async Task<List<SignedUrlVM>> SignUrlsAsync(ClaimsPrincipal user, IReadOnlyList<string> names, string openUrl)
        {
            var userId = user.FindFirstValue(HrClaimTypes.UserId) ?? throw new NotAuthenticatedException();
            var stamp = await ActiveUserStampAsync(userId) ?? throw new NotAuthenticatedException();
            var expires = DateTimeOffset.UtcNow.AddMinutes(_options.SignedUrlMinutes);
            var files = await _files.FindAsync(names.Distinct(StringComparer.OrdinalIgnoreCase).ToList());

            var signedUrls = new List<SignedUrlVM>(names.Count);
            foreach (var name in names)
            {
                var url = files.TryGetValue(name, out var file) && await _rules.MayOpenAsync(user, file)
                    ? $"{openUrl}?{SignedQuery(file, userId, expires.ToUnixTimeSeconds(), stamp)}"
                    : null;
                signedUrls.Add(new SignedUrlVM { Name = name, Url = url, ExpiresAt = url == null ? null : expires });
            }

            return signedUrls;
        }

        /// <summary>401 for an expired or invalid link, 404 when the file is gone.</summary>
        public async Task<OpenedFile> OpenAsync(OpenFileVM link)
        {
            if (link.Name == null || link.User == null || link.Signature == null)
                throw new NotAuthenticatedException("FileLinkInvalid");
            if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() >= link.Expires)
                throw new NotAuthenticatedException("FileLinkExpired");

            var stamp = await ActiveUserStampAsync(link.User);
            if (stamp == null || !SignatureMatches(link, stamp))
                throw new NotAuthenticatedException("FileLinkInvalid");

            var files = await _files.FindAsync([link.Name]);
            if (!files.TryGetValue(link.Name, out var file))
                throw new NotFoundException();

            var path = _files.PhysicalPath(file);
            if (path == null || !File.Exists(path))
                throw new NotFoundException();

            return new OpenedFile(path, file.ContentType, file.OriginalName);
        }

        private Task<string?> ActiveUserStampAsync(string userId) =>
            _context.Users
                .Where(u => u.Id == userId && u.IsActive)
                .Select(u => u.SecurityStamp)
                .FirstOrDefaultAsync();

        private string SignedQuery(StoredFile file, string userId, long expires, string stamp) =>
            $"name={Uri.EscapeDataString(file.StoredName)}&user={Uri.EscapeDataString(userId)}&expires={expires}"
            + $"&signature={Signature(file.StoredName, userId, expires, stamp)}";

        private bool SignatureMatches(OpenFileVM link, string stamp)
        {
            var expected = Encoding.ASCII.GetBytes(Signature(link.Name!, link.User!, link.Expires, stamp));
            var given = Encoding.ASCII.GetBytes(link.Signature!);
            return CryptographicOperations.FixedTimeEquals(expected, given);
        }

        private string Signature(string name, string userId, long expires, string stamp)
        {
            var payload = string.Join('|', name, userId, expires.ToString(CultureInfo.InvariantCulture), stamp);
            return Base64Url.EncodeToString(HMACSHA256.HashData(_signingKey, Encoding.UTF8.GetBytes(payload)));
        }
    }
}
