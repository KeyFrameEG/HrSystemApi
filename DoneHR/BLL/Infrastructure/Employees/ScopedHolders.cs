using BLL.Infrastructure.Auth;
using DAL;
using Helper.Auth;
using Microsoft.EntityFrameworkCore;

namespace BLL.Infrastructure.Employees
{
    /// <summary>
    /// The active users holding a permission, to find who of them sees an employee: a holder whose role also
    /// gives HrEmployee.ViewAll sees everyone, the others the employees of their scope on the day.
    /// </summary>
    public sealed class ScopedHolders
    {
        private sealed record Holder(string UserId, bool SeesAll);

        private readonly Context _context;
        private readonly List<Holder> _holders;

        private ScopedHolders(Context context, List<Holder> holders)
        {
            _context = context;
            _holders = holders;
        }

        public static async Task<ScopedHolders> LoadAsync(Context context, string permission)
        {
            var holding = context.RoleIdsGranting(permission);
            var seeingAll = context.RoleIdsGranting(Permission.HrEmployee.ViewAll);
            var holders = await context.Users
                .Where(u => u.IsActive && context.UserRoles.Any(ur => ur.UserId == u.Id && holding.Contains(ur.RoleId)))
                .Select(u => new Holder(u.Id, context.UserRoles.Any(ur => ur.UserId == u.Id && seeingAll.Contains(ur.RoleId))))
                .ToListAsync();
            return new ScopedHolders(context, holders);
        }

        public async Task<List<string>> SeeingAsync(int employeeId, DateOnly today)
        {
            var userIds = _holders.Where(h => h.SeesAll).Select(h => h.UserId).ToList();
            foreach (var holder in _holders.Where(h => !h.SeesAll))
            {
                if (await _context.ScopedEmployeeIds(holder.UserId, today).AnyAsync(s => s.EmployeeId == employeeId))
                    userIds.Add(holder.UserId);
            }
            return userIds;
        }
    }
}
