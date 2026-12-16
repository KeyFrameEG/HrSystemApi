using System.Security.Claims;
using BLL.Infrastructure.Employees;
using BLL.MangmentOpreation;
using DAL.Entities.Files;
using Helper;
using Helper.Auth;
using Microsoft.EntityFrameworkCore;

namespace BLL.Infrastructure.Files
{
    /// <summary>
    /// An issued letter's PDF opens for its employee, and for a holder of HrDocument.List or HrLetter.Issue who
    /// sees the employee; a letter carrying the pay also needs HrPackage.View or HrPayroll.View, as the salary
    /// field group.
    /// </summary>
    public class LetterFileAccessRule : IFileAccessRule
    {
        private readonly IUnitOfWork _uow;
        private readonly ICurrentUser _currentUser;
        private readonly IEmployeeScope _scope;

        public LetterFileAccessRule(IUnitOfWork uow, ICurrentUser currentUser, IEmployeeScope scope)
        {
            _uow = uow;
            _currentUser = currentUser;
            _scope = scope;
        }

        public FileArea Area => FileArea.EmployeeLetters;

        public async Task<bool> CanOpenAsync(ClaimsPrincipal user, StoredFile file)
        {
            if (await _scope.OwnEmployeeIdAsync() == file.OwnerId)
                return true;
            if (!_currentUser.HasAnyPermission(Permission.HrDocument.List, Permission.HrLetter.Issue) || !await _scope.CanViewAsync(file.OwnerId))
                return false;
            return _currentUser.IsSystemAdmin || _currentUser.HasAnyPermission(Permission.HrPackage.View, Permission.HrPayroll.View)
                || !await _uow.DbContext.IssuedLetters.AnyAsync(l => l.Document.FileId == file.Id && l.HasSalary);
        }
    }
}
