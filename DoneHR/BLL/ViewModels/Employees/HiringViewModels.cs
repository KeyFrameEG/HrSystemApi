using Microsoft.AspNetCore.Http;

namespace BLL.ViewModels.Employees
{
    /// <summary>
    /// The create-employee form, step by step. Person: UserId links an existing account; without it a new
    /// account is made from UserName, Email, the names, and the password. Job: company and branch first,
    /// then department and position; grade and cost center are taken from the position and the department
    /// when empty. Contract: the first contract, when ContractTypeId is set. A draft keeps any part of it.
    /// </summary>
    public class EmployeeFormVM
    {
        public string? UserId { get; set; }
        public string? UserName { get; set; }
        public string? Email { get; set; }
        public string? NameAr { get; set; }
        public string? NameEn { get; set; }
        public string? Phone { get; set; }

        public int? CompanyId { get; set; }
        public int? LocationId { get; set; }
        public int? DepartmentId { get; set; }
        public int? PositionId { get; set; }
        public int? GradeId { get; set; }
        public int? CostCenterId { get; set; }
        public int? ManagerEmployeeId { get; set; }

        /// <summary>Why the employee has no line manager (the top of the structure), when the line manager is required.</summary>
        public string? NoManagerReason { get; set; }

        public int? EmploymentTypeId { get; set; }
        public DateOnly? HireDate { get; set; }

        /// <summary>Empty: the hire date plus the branch country's Hiring.ProbationDays, unless the start status is Active.</summary>
        public DateOnly? ProbationEndDate { get; set; }

        /// <summary>Onboarding, Probation, or Active.</summary>
        public string? StartStatus { get; set; }

        /// <summary>Gives the account the position's suggested role too; needs HrUsers.Manage.</summary>
        public bool GrantSuggestedRole { get; set; }

        public int? ContractTypeId { get; set; }
        public DateOnly? ContractEndDate { get; set; }
        public int? NoticeDays { get; set; }
        public int? WeeklyHours { get; set; }
    }

    /// <summary>
    /// The final save (multipart form). RequestId is made once per form by the client: a retried save with
    /// the same key returns the employee already made. DraftId removes the draft the form came from.
    /// </summary>
    public class CreateEmployeeVM : EmployeeFormVM
    {
        public Guid RequestId { get; set; }
        public int? DraftId { get; set; }
        public string? Password { get; set; }
        public IFormFile? ContractFile { get; set; }
    }

    public class SaveDraftVM
    {
        /// <summary>Empty for a new draft.</summary>
        public int? Id { get; set; }

        public EmployeeFormVM Data { get; set; } = new();
    }

    public class DraftIdVM
    {
        public int Id { get; set; }
    }

    public class DraftListItemVM
    {
        public int Id { get; set; }
        public string? NameAr { get; set; }
        public string? NameEn { get; set; }

        /// <summary>The user name of whoever saved it last.</summary>
        public string? SavedBy { get; set; }

        public DateTime SavedAt { get; set; }
    }

    public class EmployeeDraftVM : DraftListItemVM
    {
        public EmployeeFormVM Data { get; set; } = new();
    }

    public class GetAccountPickerVM
    {
        public string Search { get; set; } = string.Empty;
    }

    /// <summary>An active account; EmployeeId and EmployeeCode are set when it already has a file.</summary>
    public class AccountOptionVM
    {
        public string Id { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public int? EmployeeId { get; set; }
        public string? EmployeeCode { get; set; }
    }

    public class GetManagerPickerVM
    {
        public string Search { get; set; } = string.Empty;
        public int? CompanyId { get; set; }
    }

    /// <summary>An employee in service today, with the position and department of their job record in force.</summary>
    public class ManagerOptionVM
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public string? PositionNameAr { get; set; }
        public string? PositionNameEn { get; set; }
        public string? DepartmentNameAr { get; set; }
        public string? DepartmentNameEn { get; set; }
    }

    /// <summary>One of the two: the account to link, or the work email of a new account.</summary>
    public class CheckPersonVM
    {
        public string? UserId { get; set; }
        public string? Email { get; set; }
    }

    /// <summary>Account: the account found (null when none); Employee: its file, when it has one (scenario 1).</summary>
    public class PersonCheckVM
    {
        public AccountOptionVM? Account { get; set; }
        public ExistingEmployeeVM? Employee { get; set; }
    }

    public class ExistingEmployeeVM
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public string ServiceStatus { get; set; } = string.Empty;
    }

    /// <summary>The rules of the form; the lists come from the organization and lookup endpoints.</summary>
    public class CreateOptionsVM
    {
        public List<string> StartStatuses { get; set; } = [];

        /// <summary>The fields of Hiring.RequiredFields: Phone, LineManager, EmploymentType, CostCenter, FirstContract.</summary>
        public List<string> RequiredFields { get; set; } = [];

        public bool AllowDrafts { get; set; }
        public string CodePattern { get; set; } = string.Empty;
        public string HeadcountOverflow { get; set; } = string.Empty;
        public List<CountryProbationVM> ProbationDays { get; set; } = [];

        /// <summary>Whether the signed-in user may give the position's suggested role (HrUsers.Manage).</summary>
        public bool CanGrantRoles { get; set; }
    }

    public class CountryProbationVM
    {
        public string Country { get; set; } = string.Empty;
        public int Days { get; set; }
    }

    public class NamedRefVM
    {
        public int Id { get; set; }
        public string? Code { get; set; }
        public string? NameAr { get; set; }
        public string? NameEn { get; set; }
    }

    public class BranchRefVM : NamedRefVM
    {
        public string City { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
    }

    public class CreatedContractVM
    {
        public int Id { get; set; }
        public NamedRefVM ContractType { get; set; } = new();
        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public int? NoticeDays { get; set; }
        public int? WeeklyHours { get; set; }
        public string? FileName { get; set; }
        public string? FileOriginalName { get; set; }
    }

    public class SuggestedRoleVM
    {
        public string Id { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public bool Granted { get; set; }
    }

    /// <summary>
    /// The saved employee, for the review step and the next actions. NextActions: CompleteFile, AddContract
    /// (no first contract), FollowOnboarding (an onboarding checklist was made), GrantSuggestedRole (the position
    /// suggests a role the account lacks).
    /// </summary>
    public class EmployeeCreatedVM
    {
        public int EmployeeId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public string? UserId { get; set; }
        public string? UserName { get; set; }
        public string ServiceStatus { get; set; } = string.Empty;
        public DateOnly HireDate { get; set; }
        public DateOnly? ProbationEndDate { get; set; }
        public NamedRefVM Company { get; set; } = new();
        public BranchRefVM Location { get; set; } = new();
        public NamedRefVM Sector { get; set; } = new();
        public NamedRefVM Department { get; set; } = new();
        public NamedRefVM Position { get; set; } = new();
        public NamedRefVM Grade { get; set; } = new();
        public NamedRefVM? Manager { get; set; }
        public string? NoManagerReason { get; set; }
        public NamedRefVM? EmploymentType { get; set; }
        public NamedRefVM? CostCenter { get; set; }
        public CreatedContractVM? Contract { get; set; }
        public SuggestedRoleVM? SuggestedRole { get; set; }
        public bool HasOnboardingChecklist { get; set; }
        public List<string> NextActions { get; set; } = [];
    }
}
