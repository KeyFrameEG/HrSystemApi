using System.Security.Claims;
using BLL.Infrastructure.Employees;
using BLL.MangmentOpreation;
using DAL.Entities.Files;
using Helper;
using Helper.Auth;
using Microsoft.EntityFrameworkCore;

namespace BLL.Infrastructure.Files
{
    /// <summary>An onboarding item's proof opens for a holder of HrOnboarding.Manage who sees the employee and for the owner of the item.</summary>
    public class OnboardingFileAccessRule : IFileAccessRule
    {
        private readonly IUnitOfWork _uow;
        private readonly ICurrentUser _currentUser;
        private readonly IEmployeeScope _scope;

        public OnboardingFileAccessRule(IUnitOfWork uow, ICurrentUser currentUser, IEmployeeScope scope)
        {
            _uow = uow;
            _currentUser = currentUser;
            _scope = scope;
        }

        public FileArea Area => FileArea.EmployeeOnboarding;

        public async Task<bool> CanOpenAsync(ClaimsPrincipal user, StoredFile file)
        {
            if (_currentUser.HasAnyPermission(Permission.HrOnboarding.Manage) && await _scope.CanViewAsync(file.OwnerId))
                return true;
            var context = _uow.DbContext;
            var userId = _currentUser.UserId;
            var myRoleIds = context.UserRoles.Where(ur => ur.UserId == userId).Select(ur => ur.RoleId);
            return await context.OnboardingItems.AnyAsync(i => i.ProofFileId == file.Id
                && (i.OwnerUserId == userId || (i.OwnerRoleId != null && myRoleIds.Contains(i.OwnerRoleId))));
        }
    }
}
