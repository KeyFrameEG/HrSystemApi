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
    }
}
