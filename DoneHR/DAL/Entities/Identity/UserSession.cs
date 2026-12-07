namespace DAL.Entities.Identity
{
    /// <summary>
    /// One login of a user on one device. Holds the SHA-256 hash of the current refresh token (the
    /// token itself is never stored) and of the one before it, so a refresh token used a second
    /// time is recognised and ends the session. Every access token carries the session id.
    /// </summary>
    public class UserSession : BaseEntity
    {
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        public string TokenHash { get; set; } = string.Empty;
        public string? PreviousTokenHash { get; set; }
        public DateTime ExpiresAt { get; set; }
        public DateTime? RevokedAt { get; set; }
    }
}
