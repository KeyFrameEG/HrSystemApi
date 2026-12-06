namespace Helper
{
    /// <summary>The user of the current request; UserId is null when there is no signed-in user.</summary>
    public interface ICurrentUser
    {
        string? UserId { get; }
    }
}
