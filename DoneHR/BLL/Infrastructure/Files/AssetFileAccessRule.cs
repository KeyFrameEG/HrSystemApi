using System.Security.Claims;
using BLL.Infrastructure.Employees;
using DAL.Entities.Files;
using Helper;
using Helper.Auth;

namespace BLL.Infrastructure.Files
{
    /// <summary>A proof of an asset's hand-over or return opens for its employee and for a holder of HrAsset.Manage who sees the employee.</summary>
    public class AssetFileAccessRule : IFileAccessRule
    {
        private readonly ICurrentUser _currentUser;
        private readonly IEmployeeScope _scope;

        public AssetFileAccessRule(ICurrentUser currentUser, IEmployeeScope scope)
        {
            _currentUser = currentUser;
            _scope = scope;
        }

        public FileArea Area => FileArea.EmployeeAssets;

        public async Task<bool> CanOpenAsync(ClaimsPrincipal user, StoredFile file) =>
            await _scope.OwnEmployeeIdAsync() == file.OwnerId
            || (_currentUser.HasAnyPermission(Permission.HrAsset.Manage) && await _scope.CanViewAsync(file.OwnerId));
    }
}
