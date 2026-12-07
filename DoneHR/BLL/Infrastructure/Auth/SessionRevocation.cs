using DAL;
using DAL.Entities.Identity;
using Helper;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BLL.Infrastructure.Auth
{
    /// <summary>
    /// Ends sessions when a user's access changes (pattern of Done's SessionRevocation). Changing the
    /// security stamp makes every access token issued before fail with 401 on its next request, and
    /// closing the sessions makes their refresh tokens useless, so the user logs in again and the new
    /// token carries the new roles and permissions.
    /// Call it after a change of the user's roles, a role's permissions, the active state, or the
    /// password (Identity changes the stamp itself on a password change: use EndSessionsAsync then).
    /// </summary>
    public interface ISessionRevocation : IScopedService
    {
        Task RevokeUserAsync(string userId);

        /// <summary>Every user in the role; call it before the role is deleted.</summary>
        Task RevokeRoleAsync(string roleId);

        /// <summary>Closes the user's open sessions without touching the stamp.</summary>
        Task EndSessionsAsync(string userId);

        /// <summary>Closes one session (logout, or a leaked refresh token).</summary>
        Task EndSessionAsync(string userId, int sessionId);
    }

    public class SessionRevocation : ISessionRevocation
    {
        private readonly Context _context;
        private readonly UserManager<ApplicationUser> _users;
        private readonly ICurrentUser _currentUser;

        public SessionRevocation(Context context, UserManager<ApplicationUser> users, ICurrentUser currentUser)
        {
            _context = context;
            _users = users;
            _currentUser = currentUser;
        }

        public async Task RevokeUserAsync(string userId)
        {
            var user = await _users.FindByIdAsync(userId);
            if (user == null)
                return;

            await _users.UpdateSecurityStampAsync(user);
            await EndSessionsAsync(userId);
        }

        public async Task RevokeRoleAsync(string roleId)
        {
            var userIds = await _context.UserRoles
                .Where(ur => ur.RoleId == roleId)
                .Select(ur => ur.UserId)
                .ToListAsync();

            foreach (var userId in userIds)
                await RevokeUserAsync(userId);
        }

        public Task EndSessionsAsync(string userId) =>
            EndAsync(_context.UserSessions.Where(s => s.UserId == userId));

        public Task EndSessionAsync(string userId, int sessionId) =>
            EndAsync(_context.UserSessions.Where(s => s.Id == sessionId && s.UserId == userId));

        /// <summary>One UPDATE without loading rows; the audit fields are set here because SaveChanges does not run.</summary>
        private async Task EndAsync(IQueryable<UserSession> sessions)
        {
            var now = DateTime.UtcNow;
            var by = _currentUser.UserId;
            await sessions
                .Where(s => s.RevokedAt == null)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(s => s.RevokedAt, now)
                    .SetProperty(s => s.UpdatedAt, now)
                    .SetProperty(s => s.UpdatedBy, by));
        }
    }

    /// <summary>The per-request check of an access token (JWT OnTokenValidated).</summary>
    public interface ISessionValidator : IScopedService
    {
        Task<bool> IsValidAsync(string userId, int sessionId, string stampHash);
    }

    /// <summary>
    /// One small query by primary key on every request with a token: the session is open and not
    /// expired, the user is active, and the user's security stamp is still the one in the token.
    /// No cache, so an ended session stops at once on every server instance.
    /// </summary>
    public class SessionValidator : ISessionValidator
    {
        private readonly Context _context;

        public SessionValidator(Context context)
        {
            _context = context;
        }

        public async Task<bool> IsValidAsync(string userId, int sessionId, string stampHash)
        {
            var now = DateTime.UtcNow;
            var stamp = await _context.UserSessions
                .Where(s => s.Id == sessionId && s.UserId == userId && s.RevokedAt == null && s.ExpiresAt > now && s.User!.IsActive)
                .Select(s => s.User!.SecurityStamp)
                .FirstOrDefaultAsync();

            return stamp != null && TokenHashing.Hash(stamp) == stampHash;
        }
    }
}
