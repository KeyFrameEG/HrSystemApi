using BLL.Infrastructure.Settings;
using BLL.MangmentOpreation;
using DAL.Entities.Employees;
using Helper;
using Helper.Auth;
using Helper.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BLL.Infrastructure.Employees
{
    /// <summary>
    /// The scope rule (plan section 4.3): which employee files the signed-in user may see. Every read of
    /// employee data starts from Employees(); a single record outside it answers 404, like a missing one.
    /// </summary>
    public interface IEmployeeScope : IScopedService
    {
        /// <summary>The employees the user sees: all for System Admin and HrEmployee.ViewAll, otherwise by relationship.</summary>
        IQueryable<Employee> Employees();

        /// <summary>The same rule as Employees(), for one employee.</summary>
        Task<bool> CanViewAsync(int employeeId);

        /// <summary>The signed-in user's own employee file, or null for an HR-only user.</summary>
        Task<int?> OwnEmployeeIdAsync();

        /// <summary>Whether the user sees anyone besides themself: a manager or head by relationship, or everyone.</summary>
        Task<bool> SeesOthersAsync();

        /// <summary>Before a change to an employee's records: 404 outside the scope, 409 for one's own file (changed through a request).</summary>
        Task RefuseChangeAsync(int employeeId);
    }

    public class EmployeeScope : IEmployeeScope
    {
        private readonly IUnitOfWork _uow;
        private readonly ICurrentUser _currentUser;
        private int? _ownEmployeeId;
        private bool _ownLoaded;

        public EmployeeScope(IUnitOfWork uow, ICurrentUser currentUser)
        {
            _uow = uow;
            _currentUser = currentUser;
        }

        public IQueryable<Employee> Employees()
        {
            var context = _uow.DbContext;
            if (_currentUser.IsSystemAdmin || _currentUser.HasAnyPermission(Permission.HrEmployee.ViewAll))
                return context.Employees;

            var userId = _currentUser.UserId;
            if (userId == null)
                return context.Employees.Where(e => false);

            var day = HrSettings.Today;
            return context.Employees.Where(e => context.ScopedEmployeeIds(userId, day).Any(s => s.EmployeeId == e.Id));
        }

        public Task<bool> CanViewAsync(int employeeId) => Employees().AnyAsync(e => e.Id == employeeId);

        public async Task<int?> OwnEmployeeIdAsync()
        {
            if (!_ownLoaded)
            {
                var userId = _currentUser.UserId;
                _ownEmployeeId = userId == null
                    ? null
                    : await _uow.DbContext.Users.Where(u => u.Id == userId).Select(u => u.EmployeeId).FirstOrDefaultAsync();
                _ownLoaded = true;
            }
            return _ownEmployeeId;
        }

        public async Task<bool> SeesOthersAsync()
        {
            var own = await OwnEmployeeIdAsync();
            return own is int ownId ? await Employees().AnyAsync(e => e.Id != ownId) : await Employees().AnyAsync();
        }

        public async Task RefuseChangeAsync(int employeeId)
        {
            if (!await CanViewAsync(employeeId))
                throw new NotFoundException();
            if (await OwnEmployeeIdAsync() == employeeId)
                throw new ConflictException("OwnFileThroughRequest");
        }
    }
}
