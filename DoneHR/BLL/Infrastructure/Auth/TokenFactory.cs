using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using DAL.Entities.Identity;
using Helper;
using Helper.Auth;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace BLL.Infrastructure.Auth
{
    /// <summary>The roles and permissions a token carries, read when it is issued.</summary>
    public record UserGrants(IReadOnlyList<string> Roles, IReadOnlyList<string> Permissions);

    public interface ITokenFactory : IScopedService
    {
        (string Token, DateTime ExpiresAt) CreateAccessToken(ApplicationUser user, int sessionId, UserGrants grants);

        string CreateRefreshToken();
    }

    /// <summary>Signs the access token (HS256) and makes the random refresh token.</summary>
    public class TokenFactory : ITokenFactory
    {
        private const int RefreshTokenBytes = 64;
        private readonly JwtOptions _options;

        public TokenFactory(IOptions<JwtOptions> options)
        {
            _options = options.Value;
        }

        public (string Token, DateTime ExpiresAt) CreateAccessToken(ApplicationUser user, int sessionId, UserGrants grants)
        {
            var claims = new List<Claim>
            {
                new(HrClaimTypes.UserId, user.Id),
                new(HrClaimTypes.SessionId, sessionId.ToString()),
                new(HrClaimTypes.SecurityStamp, TokenHashing.Hash(user.SecurityStamp ?? string.Empty)),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            };
            claims.AddRange(grants.Roles.Select(role => new Claim(HrClaimTypes.Role, role)));
            claims.AddRange(grants.Permissions.Select(permission => new Claim(HrClaimTypes.Permission, permission)));

            var expiresAt = DateTime.UtcNow.AddMinutes(_options.AccessTokenMinutes);
            var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Issuer = _options.Issuer,
                Audience = _options.Audience,
                Subject = new ClaimsIdentity(claims),
                Expires = expiresAt,
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(_options.SigningKeyBytes()), SecurityAlgorithms.HmacSha256),
            });
            return (token, expiresAt);
        }

        public string CreateRefreshToken() => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(RefreshTokenBytes));
    }

    /// <summary>SHA-256 as lower-case hex: refresh tokens are stored, and security stamps are put in the token, only as this hash.</summary>
    public static class TokenHashing
    {
        public static string Hash(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }
}
