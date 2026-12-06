namespace Helper.Auth
{
    /// <summary>
    /// The claim names of the access token. Short names, read as they are written (inbound claim
    /// mapping is off), so the frontend sees the same names when it decodes the token.
    /// </summary>
    public static class HrClaimTypes
    {
        public const string UserId = "sub";
        public const string Role = "role";
        public const string Permission = "perm";
        public const string SessionId = "sid";

        /// <summary>A hash of the user's security stamp at login; a change of the stamp ends the token.</summary>
        public const string SecurityStamp = "ss";
    }

    /// <summary>SystemKey values of the seeded system roles.</summary>
    public static class SystemRoleKeys
    {
        public const string SystemAdmin = "SystemAdmin";
    }
}
