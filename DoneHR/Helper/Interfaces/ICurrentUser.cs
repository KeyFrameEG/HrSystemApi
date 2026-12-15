namespace Helper
{
    /// <summary>
    /// The user of the current request. UserId is null when there is no signed-in user; SessionId is
    /// the login session the token belongs to.
    /// </summary>
    public interface ICurrentUser
    {
        string? UserId { get; }
        int? SessionId { get; }

        /// <summary>Holds the System Admin role; read from the token, which ends when the user's roles change.</summary>
        bool IsSystemAdmin { get; }

        /// <summary>Holds at least one of the permissions, read from the token's permission claims.</summary>
        bool HasAnyPermission(params string[] permissions);
    }
}
