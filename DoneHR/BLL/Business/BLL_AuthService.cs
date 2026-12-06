using BLL.Infrastructure.Auth;
using BLL.Infrastructure.Email;
using BLL.MangmentOpreation;
using BLL.Services;
using BLL.ViewModels.Auth;
using DAL.Entities.Identity;
using Helper;
using Helper.Auth;
using Helper.Exceptions;
using Helper.Resources;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace BLL.Business
{
    /// <summary>
    /// Login, refresh, logout and passwords. A login opens a UserSession; the access token carries
    /// its id, and the refresh token is rotated on every refresh. A refresh token that was already
    /// rotated and is presented again means it leaked, so its session is ended.
    /// </summary>
    public class BLL_AuthService : IAuthService
    {
        private const string WrongCredentials = "WrongCredentials";
        private const string SessionExpired = "SessionExpired";

        private readonly IUnitOfWork _uow;
        private readonly UserManager<ApplicationUser> _users;
        private readonly ITokenFactory _tokens;
        private readonly ISessionRevocation _sessions;
        private readonly IEmailSender _email;
        private readonly ICurrentUser _currentUser;
        private readonly IStringLocalizer<SharedResource> _localizer;
        private readonly JwtOptions _jwt;
        private readonly AuthOptions _auth;

        public BLL_AuthService(
            IUnitOfWork uow,
            UserManager<ApplicationUser> users,
            ITokenFactory tokens,
            ISessionRevocation sessions,
            IEmailSender email,
            ICurrentUser currentUser,
            IStringLocalizer<SharedResource> localizer,
            IOptions<JwtOptions> jwt,
            IOptions<AuthOptions> auth)
        {
            _uow = uow;
            _users = users;
            _tokens = tokens;
            _sessions = sessions;
            _email = email;
            _currentUser = currentUser;
            _localizer = localizer;
            _jwt = jwt.Value;
            _auth = auth.Value;
        }

        /// <summary>
        /// An unknown user and a wrong password get the same message. The inactive message is shown
        /// only after a correct password, so it does not tell a stranger that the account exists.
        /// </summary>
        public async Task<AuthResultVM> LoginAsync(LoginVM model)
        {
            var login = model.Login.Trim();
            var user = await _users.FindByNameAsync(login) ?? await _users.FindByEmailAsync(login);
            if (user == null)
                throw new NotAuthenticatedException(WrongCredentials);

            if (await _users.IsLockedOutAsync(user))
                throw new NotAuthenticatedException("AccountLocked");

            if (!await _users.CheckPasswordAsync(user, model.Password))
            {
                await _users.AccessFailedAsync(user);
                if (await _users.IsLockedOutAsync(user))
                    throw new NotAuthenticatedException("AccountLocked");
                throw new NotAuthenticatedException(WrongCredentials);
            }

            await _users.ResetAccessFailedCountAsync(user);
            if (!user.IsActive)
                throw new NotAuthenticatedException("AccountInactive");

            return await OpenSessionAsync(user);
        }

        public async Task<AuthResultVM> RefreshTokenAsync(RefreshTokenVM model)
        {
            var hash = TokenHashing.Hash(model.RefreshToken);
            var session = await _uow.DbContext.UserSessions
                .AsTracking()
                .Include(s => s.User)
                .FirstOrDefaultAsync(s => s.TokenHash == hash || s.PreviousTokenHash == hash)
                ?? throw new NotAuthenticatedException(SessionExpired);

            if (session.TokenHash != hash)
            {
                // An old refresh token came back: whoever holds it is not the session's owner.
                await _sessions.EndSessionAsync(session.UserId, session.Id);
                throw new NotAuthenticatedException(SessionExpired);
            }

            if (session.RevokedAt != null || session.ExpiresAt <= DateTime.UtcNow || !session.User!.IsActive)
                throw new NotAuthenticatedException(SessionExpired);

            var refreshToken = await RotateRefreshTokenAsync(session);
            return await BuildResultAsync(session.User, session, refreshToken);
        }

        /// <summary>The token's claims are checked on every request, so the session id is always there.</summary>
        public Task LogoutAsync() =>
            _sessions.EndSessionAsync(_currentUser.UserId!, _currentUser.SessionId!.Value);

        /// <summary>Every session of the user ends; this device gets a new session and tokens.</summary>
        public async Task<AuthResultVM> ChangePasswordAsync(ChangePasswordVM model)
        {
            var user = await _users.FindByIdAsync(_currentUser.UserId ?? string.Empty)
                ?? throw new NotAuthenticatedException(SessionExpired);

            var result = await _users.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (!result.Succeeded)
                throw PasswordErrors(result, nameof(ChangePasswordVM.CurrentPassword), nameof(ChangePasswordVM.NewPassword));

            await _sessions.EndSessionsAsync(user.Id);
            return await OpenSessionAsync(user);
        }

        /// <summary>The same answer whether the email exists or not, so the endpoint cannot be used to find accounts.</summary>
        public async Task ForgotPasswordAsync(ForgotPasswordVM model)
        {
            var user = await _users.FindByEmailAsync(model.Email.Trim());
            if (user == null || !user.IsActive)
                return;

            var token = Base64UrlEncoder.Encode(await _users.GeneratePasswordResetTokenAsync(user));
            var link = $"{_auth.ResetPasswordUrl}?email={Uri.EscapeDataString(user.Email!)}&token={token}";
            await _email.SendAsync(new EmailMessage(
                user.Id,
                user.Email!,
                "PasswordReset",
                _localizer["ResetPasswordEmailSubject"],
                _localizer["ResetPasswordEmailBody", link, _auth.ResetTokenMinutes]));
        }

        /// <summary>A reset ends every session and clears a lockout.</summary>
        public async Task ResetPasswordAsync(ResetPasswordVM model)
        {
            var user = await _users.FindByEmailAsync(model.Email.Trim());
            var token = DecodeResetToken(model.Token);
            if (user == null || !user.IsActive || token == null)
                throw InvalidResetLink();

            var result = await _users.ResetPasswordAsync(user, token, model.NewPassword);
            if (!result.Succeeded)
                throw PasswordErrors(result, nameof(ResetPasswordVM.Token), nameof(ResetPasswordVM.NewPassword));

            await _users.ResetAccessFailedCountAsync(user);
            await _users.SetLockoutEndDateAsync(user, null);
            await _sessions.EndSessionsAsync(user.Id);
        }

        private async Task<AuthResultVM> OpenSessionAsync(ApplicationUser user)
        {
            var refreshToken = _tokens.CreateRefreshToken();
            var session = new UserSession
            {
                UserId = user.Id,
                TokenHash = TokenHashing.Hash(refreshToken),
                ExpiresAt = DateTime.UtcNow.AddDays(_jwt.RefreshTokenDays),
            };
            await _uow.Repository<UserSession>().AddAsync(session);
            await _uow.SaveChangesAsync();

            return await BuildResultAsync(user, session, refreshToken);
        }

        private async Task<string> RotateRefreshTokenAsync(UserSession session)
        {
            var refreshToken = _tokens.CreateRefreshToken();
            session.PreviousTokenHash = session.TokenHash;
            session.TokenHash = TokenHashing.Hash(refreshToken);
            session.ExpiresAt = DateTime.UtcNow.AddDays(_jwt.RefreshTokenDays);
            try
            {
                await _uow.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                // Another request rotated the same token at the same moment.
                throw new NotAuthenticatedException(SessionExpired);
            }
            return refreshToken;
        }

        /// <summary>Roles and permissions are read again, so a token always carries the current grants.</summary>
        private async Task<UserGrants> LoadGrantsAsync(string userId)
        {
            var context = _uow.DbContext;
            var roleIds = context.UserRoles.Where(ur => ur.UserId == userId).Select(ur => ur.RoleId);
            var roles = await context.Roles
                .Where(r => roleIds.Contains(r.Id))
                .Select(r => r.Name!)
                .ToListAsync();
            var permissions = await context.RoleClaims
                .Where(rc => roleIds.Contains(rc.RoleId) && rc.ClaimType == HrClaimTypes.Permission)
                .Select(rc => rc.ClaimValue!)
                .Distinct()
                .ToListAsync();
            return new UserGrants(roles, permissions);
        }

        private async Task<AuthResultVM> BuildResultAsync(ApplicationUser user, UserSession session, string refreshToken)
        {
            var grants = await LoadGrantsAsync(user.Id);
            var (accessToken, accessExpiresAt) = _tokens.CreateAccessToken(user, session.Id, grants);
            return new AuthResultVM
            {
                AccessToken = accessToken,
                AccessTokenExpiresAt = accessExpiresAt,
                RefreshToken = refreshToken,
                RefreshTokenExpiresAt = session.ExpiresAt,
                User = new SignedInUserVM
                {
                    Id = user.Id,
                    UserName = user.UserName ?? string.Empty,
                    Email = user.Email ?? string.Empty,
                    NameAr = user.NameAr,
                    NameEn = user.NameEn,
                    PreferredLanguage = user.PreferredLanguage,
                    EmployeeId = user.EmployeeId,
                    Roles = grants.Roles,
                    Permissions = grants.Permissions,
                },
            };
        }

        private static string? DecodeResetToken(string token)
        {
            try
            {
                return Base64UrlEncoder.Decode(token);
            }
            catch (Exception e) when (e is FormatException or ArgumentException)
            {
                return null;
            }
        }

        private InputValidationException InvalidResetLink() =>
            new(new Dictionary<string, string[]> { [FieldNames.ToJson(nameof(ResetPasswordVM.Token))] = [_localizer["ResetLinkInvalid"]] });

        /// <summary>
        /// Identity's errors as field errors: a wrong current password or a bad reset token on the
        /// first field, the password rules on the new password.
        /// </summary>
        private static InputValidationException PasswordErrors(IdentityResult result, string credentialField, string newPasswordField)
        {
            var credentialCodes = new[] { nameof(IdentityErrorDescriber.PasswordMismatch), nameof(IdentityErrorDescriber.InvalidToken) };
            var errors = result.Errors
                .GroupBy(e => credentialCodes.Contains(e.Code) ? credentialField : newPasswordField)
                .ToDictionary(g => FieldNames.ToJson(g.Key), g => g.Select(e => e.Description).Distinct().ToArray());
            return new InputValidationException(errors);
        }
    }
}
