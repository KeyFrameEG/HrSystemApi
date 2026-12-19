using System.Security.Claims;
using BLL.Infrastructure.Employees;
using DAL.Entities.Files;

namespace BLL.Infrastructure.Files
{
    /// <summary>An employee's photo opens for everyone who sees the employee (the directory shows it).</summary>
    public class EmployeePhotoAccessRule : IFileAccessRule
    {
        private readonly IEmployeeScope _scope;

        public EmployeePhotoAccessRule(IEmployeeScope scope)
        {
            _scope = scope;
        }

        public FileArea Area => FileArea.EmployeePhotos;

        public Task<bool> CanOpenAsync(ClaimsPrincipal user, StoredFile file) => _scope.CanViewAsync(file.OwnerId);
    }
}
