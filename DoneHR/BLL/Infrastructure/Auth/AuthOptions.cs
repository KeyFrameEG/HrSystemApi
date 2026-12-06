using System.Text;

namespace BLL.Infrastructure.Auth
{
    /// <summary>
    /// Access token settings: section "Jwt". The signing key is in appsettings.json like Done's
    /// (the user's decision of 2026-12-06); a customer installation should override it through its
    /// own configuration (for example the environment variable Jwt__SigningKey).
    /// </summary>
    public class JwtOptions
    {
        public const string Section = "Jwt";
        private const int MinimumKeyBytes = 32;

        public string Issuer { get; set; } = string.Empty;
        public string Audience { get; set; } = string.Empty;
        public string SigningKey { get; set; } = string.Empty;
        public int AccessTokenMinutes { get; set; } = 30;
        public int RefreshTokenDays { get; set; } = 7;

        public byte[] SigningKeyBytes() => Encoding.UTF8.GetBytes(SigningKey);

        /// <summary>Stops the start when a setting is missing, so no token is ever signed with a weak key.</summary>
        public void EnsureValid()
        {
            if (SigningKeyBytes().Length < MinimumKeyBytes)
                throw new InvalidOperationException($"'{Section}:SigningKey' is not configured or is shorter than {MinimumKeyBytes} bytes.");
            if (string.IsNullOrWhiteSpace(Issuer) || string.IsNullOrWhiteSpace(Audience))
                throw new InvalidOperationException($"'{Section}:Issuer' and '{Section}:Audience' must be configured.");
            if (AccessTokenMinutes <= 0 || RefreshTokenDays <= 0)
                throw new InvalidOperationException($"'{Section}' token lifetimes must be positive.");
        }
    }

    /// <summary>Password reset settings: section "Auth".</summary>
    public class AuthOptions
    {
        public const string Section = "Auth";

        /// <summary>The frontend page that sets the new password; the link adds ?email=...&amp;token=...</summary>
        public string ResetPasswordUrl { get; set; } = string.Empty;
        public int ResetTokenMinutes { get; set; } = 30;
    }
}
