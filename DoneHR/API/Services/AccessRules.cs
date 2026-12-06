using System.Security.Claims;
using Helper.Auth;

namespace API.Services
{
    /// <summary>
    /// Checks for an endpoint that one permission policy cannot express (any of several permissions).
    /// A refusal throws Helper.Exceptions.ForbiddenException, which answers like a policy refusal.
    /// </summary>
    public static class AccessRules
    {
        /// <summary>By the role's SystemKey, which is the Name of a system role; never by a display name.</summary>
        public static bool IsSystemAdmin(this ClaimsPrincipal user) =>
            user.HasClaim(HrClaimTypes.Role, SystemRoleKeys.SystemAdmin);

        public static bool HasAnyPermission(this ClaimsPrincipal user, params string[] permissions) =>
            permissions.Any(permission => user.HasClaim(HrClaimTypes.Permission, permission));
    }
}
