using DAL;
using Helper.Auth;

namespace BLL.Infrastructure.Auth
{
    /// <summary>Which roles give a permission; the users and roles screens use it to keep a user's own access.</summary>
    public static class GrantQueries
    {
        /// <summary>System Admin holds every permission even before the seeder grants a new one.</summary>
        public static IQueryable<string> RoleIdsGranting(this Context context, string permission) =>
            context.Roles
                .Where(r => r.SystemKey == SystemRoleKeys.SystemAdmin
                    || context.RoleClaims.Any(rc => rc.RoleId == r.Id && rc.ClaimType == HrClaimTypes.Permission && rc.ClaimValue == permission))
                .Select(r => r.Id);
    }
}
