using BLL.Infrastructure.Employees;
using Microsoft.AspNetCore.Http;

namespace BLL.ViewModels.Employees
{
    /// <summary>
    /// The employee file (screen ش04): the header, the job card of the overview, the required actions, and
    /// the sections the user may open (each with whether they may edit it). A section's data comes from GetSection.
    /// </summary>
    public class EmployeeFileVM
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public string ServiceStatus { get; set; } = string.Empty;
        public List<string> Availability { get; set; } = [];

        /// <summary>The stored name of the photo, to sign through Files/SignUrls; null without a photo.</summary>
        public string? PhotoFileName { get; set; }

        public EmployeeJobCardVM Job { get; set; } = new();
        public List<RequiredActionVM> RequiredActions { get; set; } = [];

        /// <summary>The assets the employee holds now, for everyone who opens the file.</summary>
        public List<OpenAssetVM> OpenAssets { get; set; } = [];

        public List<FileSectionVM> Sections { get; set; } = [];
    }

    /// <summary>The job facts of today (plan section 2.11): one card of the overview.</summary>
    public class EmployeeJobCardVM
    {
        public NamedRefVM Company { get; set; } = new();
        public NamedRefVM Sector { get; set; } = new();
        public NamedRefVM Department { get; set; } = new();
        public NamedRefVM Position { get; set; } = new();
        public NamedRefVM Grade { get; set; } = new();
        public NamedRefVM? EmploymentType { get; set; }
        public NamedRefVM? Manager { get; set; }
        public NamedRefVM? CostCenter { get; set; }
        public BranchRefVM Location { get; set; } = new();
        public DateOnly HireDate { get; set; }
        public DateOnly? ProbationEndDate { get; set; }

        /// <summary>The start of the record shown, and why it has no line manager (the top of the structure).</summary>
        public DateOnly EffectiveFrom { get; set; }

        public string? NoManagerReason { get; set; }
    }

    /// <summary>
    /// Something to do on the file. Key: MissingIdentityDocument, IdentityDocumentExpiring, IdentityDocumentExpired,
    /// MissingBankAccount, ContractEnding, ProbationEnding; Date: the date it is about, when there is one.
    /// </summary>
    public class RequiredActionVM
    {
        public string Key { get; set; } = string.Empty;
        public DateOnly? Date { get; set; }
    }

    public class FileSectionVM
    {
        public string Key { get; set; } = string.Empty;
        public bool CanEdit { get; set; }
    }

    public class EmployeeIdVM
    {
        public int Id { get; set; }
    }

    public class GetSectionVM
    {
        public int EmployeeId { get; set; }

        /// <summary>One of FileSections: Personal, Identity, Contact, Dependents, Education, Bank.</summary>
        public string Section { get; set; } = string.Empty;
    }

    /// <summary>One section of the file; only the property of the asked section is set.</summary>
    public class EmployeeSectionVM
    {
        public string Section { get; set; } = string.Empty;
        public PersonalVM? Personal { get; set; }

        [FieldGroup("Identity")]
        public List<IdentityDocumentVM>? IdentityDocuments { get; set; }

        public ContactVM? Contact { get; set; }
        public List<DependentVM>? Dependents { get; set; }
        public EducationVM? Education { get; set; }

        [FieldGroup("Bank")]
        public BankAccountVM? Bank { get; set; }
    }

    public class PersonalVM
    {
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public NamedRefVM? Gender { get; set; }
        public DateOnly? BirthDate { get; set; }
        public NamedRefVM? Nationality { get; set; }
        public NamedRefVM? MaritalStatus { get; set; }
        public NamedRefVM? Religion { get; set; }
    }

    /// <summary>
    /// An identity document. Number: masked (the last four characters) in the file, whole in ExportMyData.
    /// Status: Valid, ExpiringSoon (within Alerts.DocumentExpiryDays), Expired, MissingData (no number or no expiry date).
    /// </summary>
    public class IdentityDocumentVM
    {
        public int Id { get; set; }
        public NamedRefVM DocumentType { get; set; } = new();
        public string? Number { get; set; }
        public DateOnly? IssueDate { get; set; }
        public DateOnly? ExpiryDate { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    /// <summary>WorkEmail is the account's email (the login), shown and not edited here.</summary>
    public class ContactVM
    {
        public string? WorkEmail { get; set; }
        public string? WorkPhone { get; set; }
        public string? PersonalEmail { get; set; }
        public string? PersonalPhone { get; set; }
        public string? Address { get; set; }
        public List<EmergencyContactVM> EmergencyContacts { get; set; } = [];
    }

    public class EmergencyContactVM
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public NamedRefVM Relationship { get; set; } = new();
        public string Phone { get; set; } = string.Empty;
        public bool IsPrimary { get; set; }
    }

    public class DependentVM
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public NamedRefVM Relationship { get; set; } = new();
        public NamedRefVM? Gender { get; set; }
        public DateOnly? BirthDate { get; set; }
    }

    public class EducationVM
    {
        public List<EducationItemVM> Education { get; set; } = [];
        public List<ExperienceItemVM> Experience { get; set; } = [];
    }

    public class EducationItemVM
    {
        public int Id { get; set; }
        public NamedRefVM EducationLevel { get; set; } = new();
        public string Institution { get; set; } = string.Empty;
        public string? Major { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
    }

    public class ExperienceItemVM
    {
        public int Id { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string JobTitle { get; set; } = string.Empty;
        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
    }

    /// <summary>Iban: masked (the last four characters) in the file, whole in ExportMyData.</summary>
    public class BankAccountVM
    {
        public NamedRefVM Bank { get; set; } = new();
        public string AccountHolderName { get; set; } = string.Empty;
        public string Iban { get; set; } = string.Empty;
    }

    /// <summary>
    /// The edit of one section (HrEmployee.Edit). Section names which property is read; the others are ignored.
    /// A list replaces the section's list: an item with Id keeps and updates it, one without is added, and one
    /// left out is removed; identity documents are never removed (an old one stays as history).
    /// </summary>
    public class EditSectionVM
    {
        public int EmployeeId { get; set; }
        public string Section { get; set; } = string.Empty;
        public PersonalEditVM? Personal { get; set; }
        public List<IdentityDocumentEditVM>? IdentityDocuments { get; set; }
        public ContactEditVM? Contact { get; set; }
        public List<DependentEditVM>? Dependents { get; set; }
        public EducationEditVM? Education { get; set; }
        public BankAccountEditVM? Bank { get; set; }
    }

    public class PersonalEditVM
    {
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public int? GenderId { get; set; }
        public DateOnly? BirthDate { get; set; }
        public int? NationalityId { get; set; }
        public int? MaritalStatusId { get; set; }
        public int? ReligionId { get; set; }
    }

    /// <summary>Number: empty on an existing document keeps the saved number.</summary>
    public class IdentityDocumentEditVM
    {
        public int? Id { get; set; }
        public int DocumentTypeId { get; set; }
        public string? Number { get; set; }
        public DateOnly? IssueDate { get; set; }
        public DateOnly? ExpiryDate { get; set; }
    }

    public class ContactEditVM
    {
        public string? WorkPhone { get; set; }
        public string? PersonalEmail { get; set; }
        public string? PersonalPhone { get; set; }
        public string? Address { get; set; }
        public List<EmergencyContactEditVM> EmergencyContacts { get; set; } = [];
    }

    public class EmergencyContactEditVM
    {
        public int? Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int RelationshipId { get; set; }
        public string Phone { get; set; } = string.Empty;
        public bool IsPrimary { get; set; }
    }

    public class DependentEditVM
    {
        public int? Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int RelationshipId { get; set; }
        public int? GenderId { get; set; }
        public DateOnly? BirthDate { get; set; }
    }

    public class EducationEditVM
    {
        public List<EducationItemEditVM> Education { get; set; } = [];
        public List<ExperienceItemEditVM> Experience { get; set; } = [];
    }

    public class EducationItemEditVM
    {
        public int? Id { get; set; }
        public int EducationLevelId { get; set; }
        public string Institution { get; set; } = string.Empty;
        public string? Major { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
    }

    public class ExperienceItemEditVM
    {
        public int? Id { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string JobTitle { get; set; } = string.Empty;
        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
    }

    /// <summary>Iban: empty keeps the saved one (the file shows it masked).</summary>
    public class BankAccountEditVM
    {
        public int BankId { get; set; }
        public string AccountHolderName { get; set; } = string.Empty;
        public string? Iban { get; set; }
    }

    public class SetPhotoVM
    {
        public int EmployeeId { get; set; }
        public IFormFile? Photo { get; set; }
    }

    /// <summary>The caller's own data (personal data law, SRS NFR-08): the file and every section, numbers whole.</summary>
    public class MyDataExportVM
    {
        public DateTime ExportedAt { get; set; }
        public EmployeeFileVM File { get; set; } = new();
        public PersonalVM Personal { get; set; } = new();

        [FieldGroup("Identity")]
        public List<IdentityDocumentVM>? IdentityDocuments { get; set; }

        public ContactVM Contact { get; set; } = new();
        public List<DependentVM> Dependents { get; set; } = [];
        public EducationVM Education { get; set; } = new();

        [FieldGroup("Bank")]
        public BankAccountVM? Bank { get; set; }
    }
}
