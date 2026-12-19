using System.Linq.Expressions;
using BLL.Infrastructure.Auth;
using BLL.Infrastructure.Persistence;
using BLL.MangmentOpreation;
using BLL.Services;
using BLL.ViewModels.Users;
using DAL.Config.Identity;
using DAL.Entities.Identity;
using Helper;
using Helper.Auth;
using Helper.Exceptions;
using Helper.Resources;
using Helper.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace BLL.Business
{
    /// <summary>
    /// HR-only users and employee accounts. Users are deactivated, never deleted. Nobody deactivates
    /// themself or takes away their own HrUsers.Manage, the last active System Admin stays, and only a
    /// System Admin gives or takes the System Admin role or changes a System Admin user, so a holder of
    /// HrUsers.Manage cannot raise themself above it.
    /// </summary>
    public class BLL_UsersService : IUsersService
    {
        private const string RoleIdsField = "roleIds";
        private const string SortByField = "sortBy";

        /// <summary>Serializes the changes that can remove an active System Admin, so two admins cannot remove each other at once.</summary>
        private const string LockSystemAdminsSql =
            "DECLARE @result int; " +
            "EXEC @result = sp_getapplock @Resource = N'HrUsers.SystemAdmins', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000; " +
            "IF @result < 0 THROW 50000, 'The System Admin lock was not granted.', 1;";

        private static readonly Dictionary<string, Expression<Func<ApplicationUser, object>>> SortKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            ["userName"] = u => u.UserName!,
            ["email"] = u => u.Email!,
            ["nameAr"] = u => u.NameAr,
            ["nameEn"] = u => u.NameEn,
            ["createdAt"] = u => u.CreatedAt,
        };

        private static readonly Dictionary<string, string> IdentityErrorFields = new()
        {
            [nameof(IdentityErrorDescriber.InvalidUserName)] = "userName",
            [nameof(IdentityErrorDescriber.InvalidEmail)] = "email",
        };

        private static readonly string[] IdentityConflicts =
        [
            nameof(IdentityErrorDescriber.DuplicateUserName),
            nameof(IdentityErrorDescriber.DuplicateEmail),
            nameof(IdentityErrorDescriber.ConcurrencyFailure),
        ];

        private readonly IUnitOfWork _uow;
        private readonly UserManager<ApplicationUser> _users;
        private readonly ISessionRevocation _sessions;
        private readonly ICurrentUser _currentUser;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public BLL_UsersService(
            IUnitOfWork uow,
            UserManager<ApplicationUser> users,
            ISessionRevocation sessions,
            ICurrentUser currentUser,
            IStringLocalizer<SharedResource> localizer)
        {
            _uow = uow;
            _users = users;
            _sessions = sessions;
            _currentUser = currentUser;
            _localizer = localizer;
        }

        public async Task<(List<UserVM> Users, int TotalCount)> GetUsersAsync(GetUsersVM model)
        {
            var query = FilterUsers(model);
            var totalCount = await query.CountAsync();
            var users = await ToUserVMs(Sort(query, model))
                .Skip((model.PageNumber - 1) * model.PageSize)
                .Take(model.PageSize)
                .ToListAsync();
            return (users, totalCount);
        }

        public async Task<UserVM> GetUserByIdAsync(string id) =>
            await ToUserVMs(_uow.DbContext.Users.Where(u => u.Id == id)).FirstOrDefaultAsync()
            ?? throw new NotFoundException();

        public async Task<string> AddUserAsync(AddUserVM model)
        {
            var roles = await KnownRolesAsync(model.RoleIds);
            if (!_currentUser.IsSystemAdmin && roles.Any(r => r.SystemKey == SystemRoleKeys.SystemAdmin))
                throw new ForbiddenException();

            var user = new ApplicationUser
            {
                UserName = model.UserName.Trim(),
                Email = model.Email.Trim(),
                NameAr = model.NameAr.Trim(),
                NameEn = model.NameEn.Trim(),
                PreferredLanguage = model.PreferredLanguage,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
            };

            await RefuseTakenUserNameOrEmailAsync(() => _uow.InTransactionAsync(async () =>
            {
                EnsureSucceeded(await _users.CreateAsync(user, model.Password));
                await AddRolesAsync(user.Id, roles.Select(r => r.Id));
            }));
            return user.Id;
        }

        public async Task EditUserAsync(EditUserVM model)
        {
            var user = await FindChangeableUserAsync(model.Id);
            user.Email = model.Email.Trim();
            user.NameAr = model.NameAr.Trim();
            user.NameEn = model.NameEn.Trim();
            user.PreferredLanguage = model.PreferredLanguage;
            await RefuseTakenUserNameOrEmailAsync(async () => EnsureSucceeded(await _users.UpdateAsync(user)));
        }

        /// <summary>Deactivating ends the user's sessions at once; activating lets them log in again.</summary>
        public async Task SetActiveAsync(SetUserActiveVM model)
        {
            var user = await FindChangeableUserAsync(model.Id);
            if (user.IsActive == model.IsActive)
                return;

            if (model.IsActive)
            {
                user.IsActive = true;
                EnsureSucceeded(await _users.UpdateAsync(user));
                return;
            }

            if (user.Id == _currentUser.UserId)
                throw new ConflictException("CannotDeactivateSelf");

            await _uow.InTransactionAsync(async () =>
            {
                if (await IsSystemAdminAsync(user.Id))
                    await EnsureAnotherActiveSystemAdminAsync(user.Id);

                user.IsActive = false;
                EnsureSucceeded(await _users.UpdateAsync(user));
                await _sessions.RevokeUserAsync(user.Id);
            });
        }

        /// <summary>
        /// Replaces the user's roles and ends their sessions, so the new grants apply at the next login.
        /// Saving the user first renews its concurrency stamp, so two admins saving the same user at once
        /// cannot both succeed. The same list again changes nothing.
        /// </summary>
        public async Task SetRolesAsync(SetUserRolesVM model)
        {
            var user = await FindChangeableUserAsync(model.UserId);
            var requested = (await KnownRolesAsync(model.RoleIds)).Select(r => r.Id).ToList();
            var current = await _uow.DbContext.UserRoles.Where(ur => ur.UserId == user.Id).Select(ur => ur.RoleId).ToListAsync();
            if (current.ToHashSet().SetEquals(requested))
                return;

            var adminRoleId = await SystemAdminRoleIdAsync();
            var adminChanges = requested.Contains(adminRoleId) != current.Contains(adminRoleId);
            if (adminChanges && !_currentUser.IsSystemAdmin)
                throw new ForbiddenException();

            if (user.Id == _currentUser.UserId
                && !await _uow.DbContext.RoleIdsGranting(Permission.HrUsers.Manage).AnyAsync(id => requested.Contains(id)))
                throw new ConflictException("CannotRemoveOwnUsersManage");

            await _uow.InTransactionAsync(async () =>
            {
                if (adminChanges && user.IsActive && !requested.Contains(adminRoleId))
                    await EnsureAnotherActiveSystemAdminAsync(user.Id);

                EnsureSucceeded(await _users.UpdateAsync(user));
                _uow.DbContext.UserRoles.RemoveRange(await _uow.DbContext.UserRoles.AsTracking()
                    .Where(ur => ur.UserId == user.Id && !requested.Contains(ur.RoleId))
                    .ToListAsync());
                await _uow.SaveChangesAsync();
                await AddRolesAsync(user.Id, requested.Except(current));
                await _sessions.RevokeUserAsync(user.Id);
            });
        }

        /// <summary>The employee table comes with P3-A1; until then no employee file exists to link.</summary>
        /// <summary>
        /// One file per account and one account per file (BR-01): a user already linked to another file, or a
        /// file already linked to another user, is refused. Linking the same pair again changes nothing.
        /// </summary>
        public async Task LinkEmployeeAsync(LinkEmployeeVM model)
        {
            var user = await FindChangeableUserAsync(model.UserId);
            if (!await _uow.DbContext.Employees.AnyAsync(e => e.Id == model.EmployeeId))
                throw new NotFoundException();
            if (user.EmployeeId == model.EmployeeId)
                return;
            if (user.EmployeeId != null)
                throw new ConflictException("UserHasEmployee");
            if (await _uow.DbContext.Users.AnyAsync(u => u.EmployeeId == model.EmployeeId))
                throw new ConflictException("EmployeeHasUser");

            user.EmployeeId = model.EmployeeId;
            try
            {
                EnsureSucceeded(await _users.UpdateAsync(user));
            }
            catch (DbUpdateException exception) when (exception.IsUniqueViolation())
            {
                throw new ConflictException("EmployeeHasUser");
            }
        }

        private IQueryable<ApplicationUser> FilterUsers(GetUsersVM model)
        {
            var context = _uow.DbContext;
            var query = context.Users.AsQueryable();

            var search = model.Search?.Trim();
            if (!string.IsNullOrEmpty(search))
            {
                var searchName = SearchText.Normalize(search);
                query = query.Where(u => u.UserName!.Contains(search) || u.Email!.Contains(search) || u.SearchName.Contains(searchName));
            }
            if (!string.IsNullOrWhiteSpace(model.RoleId))
                query = query.Where(u => context.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == model.RoleId));
            if (model.IsActive.HasValue)
                query = query.Where(u => u.IsActive == model.IsActive.Value);
            if (model.HasEmployee.HasValue)
                query = query.Where(u => (u.EmployeeId != null) == model.HasEmployee.Value);
            return query;
        }

        /// <summary>Newest first by default; the id breaks ties so pages do not repeat or skip a user.</summary>
        private IQueryable<ApplicationUser> Sort(IQueryable<ApplicationUser> query, GetUsersVM model)
        {
            if (string.IsNullOrWhiteSpace(model.SortBy))
                return query.OrderByDescending(u => u.CreatedAt).ThenBy(u => u.Id);
            if (!SortKeys.TryGetValue(model.SortBy, out var key))
                throw new InputValidationException(new Dictionary<string, string[]> { [SortByField] = [_localizer["InvalidFieldValue"]] });

            var descending = string.Equals(model.SortType, "desc", StringComparison.OrdinalIgnoreCase);
            return (descending ? query.OrderByDescending(key) : query.OrderBy(key)).ThenBy(u => u.Id);
        }

        private IQueryable<UserVM> ToUserVMs(IQueryable<ApplicationUser> users)
        {
            var context = _uow.DbContext;
            var now = DateTimeOffset.UtcNow;
            return users.Select(u => new UserVM
            {
                Id = u.Id,
                UserName = u.UserName!,
                Email = u.Email!,
                NameAr = u.NameAr,
                NameEn = u.NameEn,
                PreferredLanguage = u.PreferredLanguage,
                IsActive = u.IsActive,
                IsLockedOut = u.LockoutEnd != null && u.LockoutEnd > now,
                CreatedAt = u.CreatedAt,
                EmployeeId = u.EmployeeId,
                EmployeeCode = context.Employees.Where(e => e.Id == u.EmployeeId).Select(e => e.Code).FirstOrDefault(),
                Roles = context.UserRoles
                    .Where(ur => ur.UserId == u.Id)
                    .Join(context.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r)
                    .OrderByDescending(r => r.IsSystem)
                    .ThenBy(r => r.NameEn)
                    .Select(r => new UserRoleVM { Id = r.Id, NameAr = r.NameAr, NameEn = r.NameEn, SystemKey = r.SystemKey })
                    .ToList(),
            });
        }

        /// <summary>A System Admin user is changed only by a System Admin.</summary>
        private async Task<ApplicationUser> FindChangeableUserAsync(string userId)
        {
            var user = await _users.FindByIdAsync(userId) ?? throw new NotFoundException();
            if (!_currentUser.IsSystemAdmin && await IsSystemAdminAsync(user.Id))
                throw new ForbiddenException();
            return user;
        }

        private Task<string> SystemAdminRoleIdAsync() =>
            _uow.DbContext.Roles.Where(r => r.SystemKey == SystemRoleKeys.SystemAdmin).Select(r => r.Id).SingleAsync();

        private Task<bool> IsSystemAdminAsync(string userId) =>
            _uow.DbContext.UserRoles.AnyAsync(ur => ur.UserId == userId
                && _uow.DbContext.Roles.Any(r => r.Id == ur.RoleId && r.SystemKey == SystemRoleKeys.SystemAdmin));

        /// <summary>Call inside the transaction of the change: the lock is held until it commits.</summary>
        private async Task EnsureAnotherActiveSystemAdminAsync(string userId)
        {
            await _uow.DbContext.Database.ExecuteSqlRawAsync(LockSystemAdminsSql);
            var context = _uow.DbContext;
            var anotherAdmin = await context.UserRoles.AnyAsync(ur => ur.UserId != userId
                && context.Roles.Any(r => r.Id == ur.RoleId && r.SystemKey == SystemRoleKeys.SystemAdmin)
                && context.Users.Any(u => u.Id == ur.UserId && u.IsActive));
            if (!anotherAdmin)
                throw new ConflictException("LastSystemAdmin");
        }

        /// <summary>The requested roles without repeats; an unknown id refuses the whole request.</summary>
        private async Task<List<ApplicationRole>> KnownRolesAsync(List<string> roleIds)
        {
            var requested = roleIds.Select(id => id.Trim()).Distinct().ToList();
            var roles = await _uow.DbContext.Roles.Where(r => requested.Contains(r.Id)).ToListAsync();
            if (roles.Count != requested.Count)
                throw new InputValidationException(new Dictionary<string, string[]> { [RoleIdsField] = [_localizer["UnknownRole"]] });
            return roles;
        }

        private async Task AddRolesAsync(string userId, IEnumerable<string> roleIds)
        {
            _uow.DbContext.UserRoles.AddRange(roleIds.Select(roleId => new IdentityUserRole<string> { UserId = userId, RoleId = roleId }));
            await _uow.SaveChangesAsync();
        }

        /// <summary>
        /// A user name or email taken by another request between Identity's check and the save is refused by
        /// the unique indexes; UserManager lets that error through, so it gets the same conflict as the check.
        /// </summary>
        private static async Task RefuseTakenUserNameOrEmailAsync(Func<Task> save)
        {
            try
            {
                await save();
            }
            catch (DbUpdateException exception) when (exception.IsUniqueViolation(ApplicationUserConfig.UserNameIndex))
            {
                throw new ConflictException(nameof(IdentityErrorDescriber.DuplicateUserName));
            }
            catch (DbUpdateException exception) when (exception.IsUniqueViolation(ApplicationUserConfig.EmailIndex))
            {
                throw new ConflictException(nameof(IdentityErrorDescriber.DuplicateEmail));
            }
        }

        /// <summary>
        /// A taken user name or email, or a user saved by someone else meanwhile, is a conflict; the
        /// password rules and an invalid user name or email are field errors; anything else is a bug.
        /// </summary>
        private static void EnsureSucceeded(IdentityResult result)
        {
            if (result.Succeeded)
                return;

            var conflict = result.Errors.FirstOrDefault(e => IdentityConflicts.Contains(e.Code));
            if (conflict != null)
                throw new ConflictException(conflict.Code);

            var fieldErrors = result.Errors
                .Where(e => e.Code.StartsWith("Password") || IdentityErrorFields.ContainsKey(e.Code))
                .GroupBy(e => IdentityErrorFields.GetValueOrDefault(e.Code, "password"))
                .ToDictionary(g => g.Key, g => g.Select(e => e.Description).Distinct().ToArray());
            if (fieldErrors.Count > 0)
                throw new InputValidationException(fieldErrors);

            throw new InvalidOperationException($"User change failed: {string.Join(", ", result.Errors.Select(e => e.Code))}.");
        }
    }
}
