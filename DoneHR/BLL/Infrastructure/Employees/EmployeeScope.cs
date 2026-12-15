using BLL.Infrastructure.Settings;
using BLL.MangmentOpreation;
using DAL.Entities.Employees;
using Helper;
using Helper.Auth;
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
    }

    public class EmployeeScope : IEmployeeScope
    {
        private readonly IUnitOfWork _uow;
        private readonly ICurrentUser _currentUser;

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
    }
}
