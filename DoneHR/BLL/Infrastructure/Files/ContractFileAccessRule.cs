using System.Security.Claims;
using BLL.Infrastructure.Employees;
using DAL.Entities.Files;
using Helper;
using Helper.Auth;

namespace BLL.Infrastructure.Files
{
    /// <summary>A contract file opens for a holder of HrContract.List or HrContract.Manage who sees its employee (the file's owner).</summary>
    public class ContractFileAccessRule : IFileAccessRule
    {
        private readonly ICurrentUser _currentUser;
        private readonly IEmployeeScope _scope;

        public ContractFileAccessRule(ICurrentUser currentUser, IEmployeeScope scope)
        {
            _currentUser = currentUser;
            _scope = scope;
        }

        public FileArea Area => FileArea.EmployeeContracts;

        public async Task<bool> CanOpenAsync(ClaimsPrincipal user, StoredFile file) =>
            _currentUser.HasAnyPermission(Permission.HrContract.List, Permission.HrContract.Manage)
            && await _scope.CanViewAsync(file.OwnerId);
    }
}
