using BLL.Infrastructure.Audit;
using BLL.Infrastructure.Auth;
using Helper;
using Helper.Auth;
using Helper.Exceptions;

namespace BLL.Infrastructure.Employees
{
    /// <summary>The sections of the employee file (screen ش04) that this part shows and edits.</summary>
    public static class FileSections
    {
        public const string Personal = "Personal";
        public const string Identity = "Identity";
        public const string Contact = "Contact";
        public const string Dependents = "Dependents";
        public const string Education = "Education";
        public const string Bank = "Bank";

        public static readonly string[] All = [Personal, Identity, Contact, Dependents, Education, Bank];
    }

    /// <summary>What the signed-in user may do on one employee's file.</summary>
    public sealed class FileViewer
    {
        private readonly ICurrentUser _currentUser;

        public FileViewer(ICurrentUser currentUser, bool isOwner)
        {
            _currentUser = currentUser;
            IsOwner = isOwner;
        }

        public bool IsOwner { get; }

        /// <summary>
        /// Identity and bank follow their field group (plan section 4.5); the other sections are for the employee
        /// and HR (HrEmployee.List, ViewAll, Edit). A manager by relationship gets the overview and the job only.
        /// </summary>
        public bool CanRead(string section) => section switch
        {
            FileSections.Identity => SeesGroup(SensitiveFieldGroups.Identity),
            FileSections.Bank => SeesGroup(SensitiveFieldGroups.Bank),
            _ => IsOwner || IsHr,
        };

        /// <summary>HR edits with HrEmployee.Edit a section it may read; nobody edits their own file (a data change request does).</summary>
        public bool CanEdit(string section) =>
            !IsOwner && (_currentUser.IsSystemAdmin || _currentUser.HasAnyPermission(Permission.HrEmployee.Edit)) && CanRead(section);

        public bool SeesGroup(string key)
        {
            var rule = FieldAccessMatrix.Rules.First(r => r.Key == key);
            return (IsOwner && rule.OwnerSees) || _currentUser.IsSystemAdmin || _currentUser.HasAnyPermission(rule.Permissions);
        }

        private bool IsHr =>
            _currentUser.IsSystemAdmin
            || _currentUser.HasAnyPermission(Permission.HrEmployee.List, Permission.HrEmployee.ViewAll, Permission.HrEmployee.Edit);
    }

    /// <summary>Opens an employee's file for the signed-in user: 404 outside the scope (plan section 4.3).</summary>
    public interface IEmployeeFileAccess : IScopedService
    {
        Task<FileViewer> OpenAsync(int employeeId);
    }

    public class EmployeeFileAccess : IEmployeeFileAccess
    {
        private readonly IEmployeeScope _scope;
        private readonly ICurrentUser _currentUser;

        public EmployeeFileAccess(IEmployeeScope scope, ICurrentUser currentUser)
        {
            _scope = scope;
            _currentUser = currentUser;
        }

        public async Task<FileViewer> OpenAsync(int employeeId)
        {
            if (!await _scope.CanViewAsync(employeeId))
                throw new NotFoundException();
            return new FileViewer(_currentUser, await _scope.OwnEmployeeIdAsync() == employeeId);
        }
    }
}
