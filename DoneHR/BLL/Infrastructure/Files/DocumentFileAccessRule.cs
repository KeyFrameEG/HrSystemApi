using System.Security.Claims;
using BLL.Infrastructure.Employees;
using DAL.Entities.Files;
using Helper;
using Helper.Auth;

namespace BLL.Infrastructure.Files
{
    /// <summary>A document's file opens for its employee, and for a holder of HrDocument.List who sees the employee (the file's owner).</summary>
    public class DocumentFileAccessRule : IFileAccessRule
    {
        private readonly ICurrentUser _currentUser;
        private readonly IEmployeeScope _scope;

        public DocumentFileAccessRule(ICurrentUser currentUser, IEmployeeScope scope)
        {
            _currentUser = currentUser;
            _scope = scope;
        }

        public FileArea Area => FileArea.EmployeeDocuments;

        public async Task<bool> CanOpenAsync(ClaimsPrincipal user, StoredFile file) =>
            await _scope.OwnEmployeeIdAsync() == file.OwnerId
            || (_currentUser.HasAnyPermission(Permission.HrDocument.List) && await _scope.CanViewAsync(file.OwnerId));
    }
}
