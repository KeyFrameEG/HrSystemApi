using BLL.Infrastructure.Employees;
using Helper;
using Microsoft.AspNetCore.Http;

namespace BLL.ViewModels.Employees
{
    /// <summary>
    /// The contracts screen (ش06): one row per contract, its latest version. ExpiresWithinDays keeps the
    /// contracts whose end comes within 30, 60, or 90 days; Status is Draft, AwaitingSignature, Active, or
    /// Ended; Search matches the employee's name or code; DepartmentId is the employee's current department.
    /// </summary>
    public class GetContractsVM : PagingParameters
    {
        public int? EmployeeId { get; set; }
        public int? DepartmentId { get; set; }
        public int? ExpiresWithinDays { get; set; }
        public string? Status { get; set; }
        public string? Search { get; set; }
    }

    /// <summary>Id is any version of the contract.</summary>
    public class GetContractVersionsVM
    {
        public int Id { get; set; }
    }

    /// <summary>
    /// A version of a contract. ContractId is shared by all the versions of one contract (its first version's
    /// id); Change is Original, Amendment, or Renewal. DaysLeft counts to the end date while it has not passed.
    /// PayTerms only reaches who sees the salary field group.
    /// </summary>
    public class ContractVM
    {
        public int Id { get; set; }
        public int ContractId { get; set; }
        public int Version { get; set; }
        public string Change { get; set; } = string.Empty;
        public NamedRefVM Employee { get; set; } = new();
        public NamedRefVM ContractType { get; set; } = new();
        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public int? DaysLeft { get; set; }
        public int? ProbationDays { get; set; }
        public int? NoticeDays { get; set; }
        public int? WeeklyHours { get; set; }

        [FieldGroup("Salary")]
        public string? PayTerms { get; set; }

        public string Status { get; set; } = string.Empty;
        public string? FileName { get; set; }
        public string? FileOriginalName { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// The terms of a version. Status is Draft, AwaitingSignature, or Active (signed); Draft when left out.
    /// PayTerms needs HrPackage.View; without it the pay terms of the version before are kept.
    /// </summary>
    public class ContractDataVM
    {
        public int ContractTypeId { get; set; }
        public DateOnly? StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public int? ProbationDays { get; set; }
        public int? NoticeDays { get; set; }
        public int? WeeklyHours { get; set; }
        public string? PayTerms { get; set; }
        public string? Status { get; set; }
        public IFormFile? File { get; set; }
    }

    public class AddContractVM : ContractDataVM
    {
        public int EmployeeId { get; set; }
    }

    /// <summary>Id is the latest version: a draft or one awaiting signature is edited as it is, a signed one is amended by a new version.</summary>
    public class EditContractVM : ContractDataVM
    {
        public int Id { get; set; }
    }

    /// <summary>Id is the latest version, signed and with an end date; the renewal starts after that end.</summary>
    public class RenewContractVM : ContractDataVM
    {
        public int Id { get; set; }
    }
}
