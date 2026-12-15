using BLL.Infrastructure.Auth;
using BLL.Infrastructure.Persistence;
using BLL.MangmentOpreation;
using BLL.Services;
using BLL.ViewModels.Roles;
using DAL.Entities.Identity;
using Helper;
using Helper.Auth;
using Helper.Exceptions;
using Helper.Resources;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace BLL.Business
{
    /// <summary>
    /// Roles and their permissions. A role created here has an internal Name equal to its id; only system
    /// roles have a readable Name (their SystemKey). System Admin always holds every permission, so its list
    /// cannot be changed and the admin cannot lock everyone out of this screen. Nobody takes HrUsers.Manage
    /// away from themself here either.
    /// </summary>
    public class BLL_RolesService : IRolesService
    {
        private const string PermissionsField = "permissions";

        private readonly IUnitOfWork _uow;
        private readonly RoleManager<ApplicationRole> _roles;
        private readonly ISessionRevocation _sessions;
        private readonly ICurrentUser _currentUser;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public BLL_RolesService(
            IUnitOfWork uow,
            RoleManager<ApplicationRole> roles,
            ISessionRevocation sessions,
            ICurrentUser currentUser,
            IStringLocalizer<SharedResource> localizer)
        {
            _uow = uow;
            _roles = roles;
            _sessions = sessions;
            _currentUser = currentUser;
            _localizer = localizer;
        }

        public async Task<List<RoleVM>> GetRolesAsync()
        {
            var context = _uow.DbContext;
            return await context.Roles
                .OrderByDescending(r => r.IsSystem)
                .ThenBy(r => r.NameEn)
                .Select(r => new RoleVM
                {
                    Id = r.Id,
                    NameAr = r.NameAr,
                    NameEn = r.NameEn,
                    IsSystem = r.IsSystem,
                    SystemKey = r.SystemKey,
                    UsersCount = context.UserRoles.Count(ur => ur.RoleId == r.Id),
                    Permissions = context.RoleClaims
                        .Where(rc => rc.RoleId == r.Id && rc.ClaimType == HrClaimTypes.Permission)
                        .Select(rc => rc.ClaimValue!)
                        .ToList(),
                })
                .ToListAsync();
        }

        public async Task<List<PermissionGroupVM>> GetPermissionsAsync()
        {
            var rows = await _uow.DbContext.PermissionDefinitions.OrderBy(p => p.SortOrder).ToListAsync();
            return rows
                .GroupBy(p => p.GroupKey)
                .Select(group => new PermissionGroupVM
                {
                    Key = group.Key,
                    NameAr = group.First().GroupNameAr,
                    NameEn = group.First().GroupNameEn,
                    Permissions = group.Select(p => new PermissionVM { Key = p.Key, NameAr = p.NameAr, NameEn = p.NameEn }).ToList(),
                })
                .ToList();
        }

        public async Task<string> AddRoleAsync(AddRoleVM model)
        {
            var role = new ApplicationRole { NameAr = model.NameAr.Trim(), NameEn = model.NameEn.Trim() };
            role.Name = role.Id;
            await EnsureNamesFreeAsync(role.NameAr, role.NameEn, exceptRoleId: null);
            var permissions = await KnownPermissionsAsync(model.Permissions);

            await RefuseTakenNamesAsync(() => _uow.InTransactionAsync(async () =>
            {
                EnsureSucceeded(await _roles.CreateAsync(role));
                await GrantAsync(role.Id, permissions);
            }));
            return role.Id;
        }

        public async Task EditRoleAsync(EditRoleVM model)
        {
            var role = await FindRoleAsync(model.Id);
            role.NameAr = model.NameAr.Trim();
            role.NameEn = model.NameEn.Trim();
            await EnsureNamesFreeAsync(role.NameAr, role.NameEn, exceptRoleId: role.Id);
            await RefuseTakenNamesAsync(async () => EnsureSucceeded(await _roles.UpdateAsync(role)));
        }

        /// <summary>
        /// Replaces the role's permissions and ends the sessions of its users, so the change applies at
        /// their next login. Saving the role renews its concurrency stamp, so two admins saving the same
        /// role at once cannot both succeed.
        /// </summary>
        public async Task SetRolePermissionsAsync(SetRolePermissionsVM model)
        {
            var role = await FindRoleAsync(model.RoleId);
            if (role.SystemKey == SystemRoleKeys.SystemAdmin)
                throw new ConflictException("SystemAdminPermissionsFixed");

            var requested = await KnownPermissionsAsync(model.Permissions);
            var current = await PermissionClaims(role.Id).Select(rc => rc.ClaimValue!).ToListAsync();
            if (current.ToHashSet().SetEquals(requested))
                return;
            if (current.Contains(Permission.HrUsers.Manage) && !requested.Contains(Permission.HrUsers.Manage))
                await EnsureCurrentUserKeepsUsersManageAsync(role.Id);

            await _uow.InTransactionAsync(async () =>
            {
                EnsureSucceeded(await _roles.UpdateAsync(role));
                _uow.DbContext.RoleClaims.RemoveRange(
                    await PermissionClaims(role.Id).AsTracking().Where(rc => !requested.Contains(rc.ClaimValue!)).ToListAsync());
                await _uow.SaveChangesAsync();
                await GrantAsync(role.Id, requested.Except(current).ToList());
                await _sessions.RevokeRoleAsync(role.Id);
            });
        }

        public async Task DeleteRoleAsync(DeleteRoleVM model)
        {
            var role = await FindRoleAsync(model.Id);
            if (role.IsSystem)
                throw new ConflictException("SystemRoleCannotBeDeleted");
            if (await _uow.DbContext.UserRoles.AnyAsync(ur => ur.RoleId == role.Id))
                throw new ConflictException("RoleHasUsers");
            if (await _uow.DbContext.Positions.AnyAsync(p => p.SuggestedRoleId == role.Id))
                throw new ConflictException("RoleSuggestedByPositions");

            // Removed through the context so the audit log records each grant; a database cascade would remove them unseen.
            _uow.DbContext.RoleClaims.RemoveRange(
                await _uow.DbContext.RoleClaims.AsTracking().Where(rc => rc.RoleId == role.Id).ToListAsync());
            EnsureSucceeded(await _roles.DeleteAsync(role));
        }

        public List<FieldAccessVM> GetFieldAccessMatrix() =>
            FieldAccessMatrix.Rules
                .Select(rule => new FieldAccessVM
                {
                    Key = rule.Key,
                    Name = _localizer[$"FieldGroup{rule.Key}"],
                    WhoSees = _localizer[$"FieldGroup{rule.Key}Who"],
                    Permissions = rule.Permissions.ToList(),
                    ViewIsLogged = rule.ViewIsLogged,
                })
                .ToList();

        private async Task<ApplicationRole> FindRoleAsync(string roleId) =>
            await _roles.FindByIdAsync(roleId) ?? throw new NotFoundException();

        private IQueryable<IdentityRoleClaim<string>> PermissionClaims(string roleId) =>
            _uow.DbContext.RoleClaims.Where(rc => rc.RoleId == roleId && rc.ClaimType == HrClaimTypes.Permission);

        /// <summary>The role is losing HrUsers.Manage: refused when it is the only one of the signed-in user's roles that gives it.</summary>
        private async Task EnsureCurrentUserKeepsUsersManageAsync(string roleId)
        {
            var context = _uow.DbContext;
            var myRoleIds = context.UserRoles.Where(ur => ur.UserId == _currentUser.UserId).Select(ur => ur.RoleId);
            if (!await myRoleIds.AnyAsync(id => id == roleId))
                return;

            var keptByAnotherRole = await context.RoleIdsGranting(Permission.HrUsers.Manage)
                .AnyAsync(id => id != roleId && myRoleIds.Contains(id));
            if (!keptByAnotherRole)
                throw new ConflictException("CannotRemoveOwnUsersManage");
        }

        private async Task EnsureNamesFreeAsync(string nameAr, string nameEn, string? exceptRoleId)
        {
            var taken = await _uow.DbContext.Roles
                .AnyAsync(r => r.Id != exceptRoleId && (r.NameAr == nameAr || r.NameEn == nameEn));
            if (taken)
                throw new ConflictException("RoleNameExists");
        }

        /// <summary>
        /// A name taken by another request between the check and the save is refused by the unique name indexes;
        /// RoleManager lets that error through, so it is turned into the same conflict here.
        /// </summary>
        private static async Task RefuseTakenNamesAsync(Func<Task> save)
        {
            try
            {
                await save();
            }
            catch (DbUpdateException exception) when (exception.IsUniqueViolation())
            {
                throw new ConflictException("RoleNameExists");
            }
        }

        /// <summary>
        /// The requested keys as they are stored, without repeats. The comparison in SQL ignores case, so
        /// the stored spelling is returned: the token's permission check is case-sensitive.
        /// </summary>
        private async Task<List<string>> KnownPermissionsAsync(List<string> keys)
        {
            var requested = keys.Select(k => k.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var known = await _uow.DbContext.PermissionDefinitions
                .Where(p => requested.Contains(p.Key))
                .Select(p => p.Key)
                .ToListAsync();
            if (known.Count != requested.Count)
                throw new InputValidationException(new Dictionary<string, string[]> { [PermissionsField] = [_localizer["UnknownPermission"]] });
            return known;
        }

        private async Task GrantAsync(string roleId, List<string> permissions)
        {
            if (permissions.Count == 0)
                return;

            _uow.DbContext.RoleClaims.AddRange(permissions.Select(p =>
                new IdentityRoleClaim<string> { RoleId = roleId, ClaimType = HrClaimTypes.Permission, ClaimValue = p }));
            await _uow.SaveChangesAsync();
        }

        /// <summary>A role saved by someone else in the meantime is a conflict; any other Identity failure is a bug.</summary>
        private static void EnsureSucceeded(IdentityResult result)
        {
            if (result.Succeeded)
                return;
            if (result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.ConcurrencyFailure)))
                throw new ConflictException(nameof(IdentityErrorDescriber.ConcurrencyFailure));
            throw new InvalidOperationException($"Role change failed: {string.Join(", ", result.Errors.Select(e => e.Code))}.");
        }
    }
}
