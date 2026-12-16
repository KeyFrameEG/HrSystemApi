using BLL.Infrastructure.Audit;
using BLL.Infrastructure.Employees;
using BLL.Infrastructure.Files;
using BLL.Infrastructure.Settings;
using BLL.MangmentOpreation;
using BLL.Services;
using BLL.ViewModels.Employees;
using DAL.Entities.Employees;
using DAL.Seeder;
using Helper;
using Helper.Auth;
using Helper.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BLL.Business
{
    /// <summary>
    /// Reading the employee file (screen ش04): the header and job card for everyone in scope, each section for
    /// the users allowed to read it (FileViewer), numbers masked, and the employee's own data export.
    /// </summary>
    public class BLL_EmployeeFileService : IEmployeeFileService
    {
        private const int VisibleTail = 4;

        private readonly IUnitOfWork _uow;
        private readonly IEmployeeFileAccess _access;
        private readonly IEmployeeScope _scope;
        private readonly IFieldGroupFilter _fieldGroups;
        private readonly IHrSettings _settings;
        private readonly IFileStore _files;
        private readonly ICurrentUser _currentUser;

        public BLL_EmployeeFileService(
            IUnitOfWork uow,
            IEmployeeFileAccess access,
            IEmployeeScope scope,
            IFieldGroupFilter fieldGroups,
            IHrSettings settings,
            IFileStore files,
            ICurrentUser currentUser)
        {
            _uow = uow;
            _access = access;
            _scope = scope;
            _fieldGroups = fieldGroups;
            _settings = settings;
            _files = files;
            _currentUser = currentUser;
        }

        public async Task<EmployeeFileVM> GetEmployeeByIdAsync(int id)
        {
            var viewer = await _access.OpenAsync(id);
            return await FileAsync(id, viewer);
        }

        public async Task<EmployeeSectionVM> GetSectionAsync(GetSectionVM model)
        {
            var viewer = await _access.OpenAsync(model.EmployeeId);
            if (!viewer.CanRead(model.Section))
                throw new ForbiddenException();

            var section = new EmployeeSectionVM { Section = model.Section };
            var id = model.EmployeeId;
            switch (model.Section)
            {
                case FileSections.Personal: section.Personal = await PersonalAsync(id); break;
                case FileSections.Identity: section.IdentityDocuments = Masked(await IdentityDocumentsAsync(id)); break;
                case FileSections.Contact: section.Contact = await ContactAsync(id); break;
                case FileSections.Dependents: section.Dependents = await DependentsAsync(id); break;
                case FileSections.Education: section.Education = await EducationAsync(id); break;
                case FileSections.Bank: section.Bank = Masked(await BankAsync(id)); break;
            }
            await _fieldGroups.ApplyAsync(section, id);
            return section;
        }

        /// <summary>The caller's own file with every section and the numbers whole; a user without a file gets 404.</summary>
        public async Task<MyDataExportVM> ExportMyDataAsync()
        {
            var id = await _scope.OwnEmployeeIdAsync() ?? throw new NotFoundException();
            var export = new MyDataExportVM
            {
                ExportedAt = DateTime.UtcNow,
                File = await FileAsync(id, await _access.OpenAsync(id)),
                Personal = await PersonalAsync(id),
                IdentityDocuments = await IdentityDocumentsAsync(id),
                Contact = await ContactAsync(id),
                Dependents = await DependentsAsync(id),
                Education = await EducationAsync(id),
                Bank = await BankAsync(id),
            };
            await _fieldGroups.ApplyAsync(export, id);
            return export;
        }

        /// <summary>A new photo replaces the shown one; it opens for everyone who sees the employee.</summary>
        public async Task SetPhotoAsync(SetPhotoVM model)
        {
            var viewer = await _access.OpenAsync(model.EmployeeId);
            if (viewer.IsOwner)
                throw new ConflictException("OwnFileThroughRequest");

            var employee = await _uow.DbContext.Employees.AsTracking().FirstAsync(e => e.Id == model.EmployeeId);
            employee.Photo = await _files.AddAsync(new FileUpload(model.Photo!, UploadKind.Image, FileArea.EmployeePhotos, employee.Id));
            await _uow.SaveChangesAsync();
        }

        private async Task<EmployeeFileVM> FileAsync(int id, FileViewer viewer)
        {
            var context = _uow.DbContext;
            var file = await context.EmployeeJobRecords.Current(context, HrSettings.Today).Where(j => j.EmployeeId == id)
                .Select(j => new EmployeeFileVM
                {
                    Id = j.EmployeeId,
                    Code = j.Employee.Code,
                    NameAr = j.Employee.NameAr,
                    NameEn = j.Employee.NameEn,
                    ServiceStatus = j.Employee.ServiceStatus.ToString(),
                    PhotoFileName = j.Employee.Photo != null ? j.Employee.Photo.StoredName : null,
                    Job = new EmployeeJobCardVM
                    {
                        Company = new NamedRefVM { Id = j.CompanyId, Code = j.Company.Code, NameAr = j.Company.NameAr, NameEn = j.Company.NameEn },
                        Sector = new NamedRefVM { Id = j.Department.SectorId, Code = j.Department.Sector.Code, NameAr = j.Department.Sector.NameAr, NameEn = j.Department.Sector.NameEn },
                        Department = new NamedRefVM { Id = j.DepartmentId, Code = j.Department.Code, NameAr = j.Department.NameAr, NameEn = j.Department.NameEn },
                        Position = new NamedRefVM { Id = j.PositionId, NameAr = j.Position.NameAr, NameEn = j.Position.NameEn },
                        Grade = new NamedRefVM { Id = j.GradeId, Code = j.Grade.Code, NameAr = j.Grade.NameAr, NameEn = j.Grade.NameEn },
                        EmploymentType = j.EmploymentType == null ? null : new NamedRefVM { Id = j.EmploymentType.Id, NameAr = j.EmploymentType.NameAr, NameEn = j.EmploymentType.NameEn },
                        Manager = j.Manager == null ? null : new NamedRefVM { Id = j.Manager.Id, Code = j.Manager.Code, NameAr = j.Manager.NameAr, NameEn = j.Manager.NameEn },
                        CostCenter = j.CostCenter == null ? null : new NamedRefVM { Id = j.CostCenter.Id, Code = j.CostCenter.Code, NameAr = j.CostCenter.NameAr, NameEn = j.CostCenter.NameEn },
                        Location = new BranchRefVM { Id = j.LocationId, NameAr = j.Location.NameAr, NameEn = j.Location.NameEn, City = j.Location.City, Country = j.Location.Country },
                        HireDate = j.Employee.HireDate,
                        ProbationEndDate = j.Employee.ProbationEndDate,
                        EffectiveFrom = j.EffectiveFrom,
                        NoManagerReason = j.ManagerEmployeeId == null ? j.Reason : null,
                    },
                })
                .SingleAsync();

            file.RequiredActions = await RequiredActionsAsync(id, file, viewer);
            file.Sections = [.. FileSections.All.Where(viewer.CanRead).Select(s => new FileSectionVM { Key = s, CanEdit = viewer.CanEdit(s) })];
            return file;
        }

        /// <summary>
        /// What is missing or ending on the file, each shown to who handles it: identity and bank to who sees
        /// those groups, the contract to the employee and contract holders, the probation to everyone in scope.
        /// </summary>
        private async Task<List<RequiredActionVM>> RequiredActionsAsync(int id, EmployeeFileVM file, FileViewer viewer)
        {
            var today = HrSettings.Today;
            var actions = new List<RequiredActionVM>();
            if (viewer.SeesGroup(SensitiveFieldGroups.Identity))
                actions.AddRange(IdentityActions(await IdentityDocumentsAsync(id)));
            if (viewer.SeesGroup(SensitiveFieldGroups.Bank) && !await _uow.DbContext.EmployeeBankAccounts.AnyAsync(b => b.EmployeeId == id))
                actions.Add(new RequiredActionVM { Key = "MissingBankAccount" });

            if ((viewer.IsOwner || _currentUser.IsSystemAdmin || _currentUser.HasAnyPermission(Permission.HrContract.List, Permission.HrContract.Manage))
                && await ContractEndingSoonAsync(id) is DateOnly contractEnd)
                actions.Add(new RequiredActionVM { Key = "ContractEnding", Date = contractEnd });

            var probationDays = int.Parse(await _settings.GetAsync(SettingKeys.ProbationEndDays));
            if (file.ServiceStatus == nameof(ServiceStatus.Probation) && file.Job.ProbationEndDate is DateOnly probationEnd
                && probationEnd <= today.AddDays(probationDays))
                actions.Add(new RequiredActionVM { Key = "ProbationEnding", Date = probationEnd });
            return actions;
        }

        /// <summary>The end of the latest contract when it falls within Alerts.ContractExpiryDays; null otherwise.</summary>
        private async Task<DateOnly?> ContractEndingSoonAsync(int id)
        {
            var today = HrSettings.Today;
            var contractDays = int.Parse(await _settings.GetAsync(SettingKeys.ContractExpiryDays));
            var end = await _uow.DbContext.EmployeeContracts.Where(c => c.EmployeeId == id)
                .OrderByDescending(c => c.StartDate).Select(c => c.EndDate).FirstOrDefaultAsync();
            return end >= today && end <= today.AddDays(contractDays) ? end : null;
        }

        /// <summary>No identity document at all, or the latest of a type expiring or expired; an older one replaced by a newer is history.</summary>
        private static IEnumerable<RequiredActionVM> IdentityActions(List<IdentityDocumentVM> documents)
        {
            if (documents.Count == 0)
            {
                yield return new RequiredActionVM { Key = "MissingIdentityDocument" };
                yield break;
            }
            foreach (var latest in documents.GroupBy(d => d.DocumentType.Id).Select(g => g.First()))
            {
                if (latest.Status == DocumentStatuses.Expired)
                    yield return new RequiredActionVM { Key = "IdentityDocumentExpired", Date = latest.ExpiryDate };
                else if (latest.Status == DocumentStatuses.ExpiringSoon)
                    yield return new RequiredActionVM { Key = "IdentityDocumentExpiring", Date = latest.ExpiryDate };
            }
        }

        private Task<PersonalVM> PersonalAsync(int id) =>
            _uow.DbContext.Employees.Where(e => e.Id == id).Select(e => new PersonalVM
            {
                NameAr = e.NameAr,
                NameEn = e.NameEn,
                Gender = e.Gender == null ? null : new NamedRefVM { Id = e.Gender.Id, NameAr = e.Gender.NameAr, NameEn = e.Gender.NameEn },
                BirthDate = e.BirthDate,
                Nationality = e.Nationality == null ? null : new NamedRefVM { Id = e.Nationality.Id, NameAr = e.Nationality.NameAr, NameEn = e.Nationality.NameEn },
                MaritalStatus = e.MaritalStatus == null ? null : new NamedRefVM { Id = e.MaritalStatus.Id, NameAr = e.MaritalStatus.NameAr, NameEn = e.MaritalStatus.NameEn },
                Religion = e.Religion == null ? null : new NamedRefVM { Id = e.Religion.Id, NameAr = e.Religion.NameAr, NameEn = e.Religion.NameEn },
            }).SingleAsync();

        /// <summary>The identity documents, newest first in each type, with their status.</summary>
        private async Task<List<IdentityDocumentVM>> IdentityDocumentsAsync(int id)
        {
            var alertDays = int.Parse(await _settings.GetAsync(SettingKeys.DocumentExpiryDays));
            var documents = await _uow.DbContext.EmployeeDocuments
                .Where(d => d.EmployeeId == id && IdentityNumberRules.IdentityTypes.Contains(d.DocumentType.SystemKey!))
                .OrderBy(d => d.DocumentTypeId).ThenByDescending(d => d.ExpiryDate).ThenByDescending(d => d.Id)
                .Select(d => new IdentityDocumentVM
                {
                    Id = d.Id,
                    DocumentType = new NamedRefVM { Id = d.DocumentTypeId, NameAr = d.DocumentType.NameAr, NameEn = d.DocumentType.NameEn },
                    Number = d.Number,
                    IssueDate = d.IssueDate,
                    ExpiryDate = d.ExpiryDate,
                })
                .ToListAsync();
            var today = HrSettings.Today;
            foreach (var document in documents)
                document.Status = DocumentStatuses.Of(document.Number == null || document.ExpiryDate == null, document.ExpiryDate, today, alertDays);
            return documents;
        }

        private async Task<ContactVM> ContactAsync(int id)
        {
            var context = _uow.DbContext;
            var contact = await context.Employees.Where(e => e.Id == id).Select(e => new ContactVM
            {
                WorkEmail = context.Users.Where(u => u.EmployeeId == e.Id).Select(u => u.Email).FirstOrDefault(),
                WorkPhone = e.WorkPhone,
                PersonalEmail = e.PersonalEmail,
                PersonalPhone = e.PersonalPhone,
                Address = e.Address,
            }).SingleAsync();
            contact.EmergencyContacts = await context.EmergencyContacts.Where(c => c.EmployeeId == id)
                .OrderByDescending(c => c.IsPrimary).ThenBy(c => c.Id)
                .Select(c => new EmergencyContactVM
                {
                    Id = c.Id,
                    Name = c.Name,
                    Relationship = new NamedRefVM { Id = c.RelationshipId, NameAr = c.Relationship.NameAr, NameEn = c.Relationship.NameEn },
                    Phone = c.Phone,
                    IsPrimary = c.IsPrimary,
                })
                .ToListAsync();
            return contact;
        }

        private Task<List<DependentVM>> DependentsAsync(int id) =>
            _uow.DbContext.EmployeeDependents.Where(d => d.EmployeeId == id).OrderBy(d => d.Id)
                .Select(d => new DependentVM
                {
                    Id = d.Id,
                    Name = d.Name,
                    Relationship = new NamedRefVM { Id = d.RelationshipId, NameAr = d.Relationship.NameAr, NameEn = d.Relationship.NameEn },
                    Gender = d.Gender == null ? null : new NamedRefVM { Id = d.Gender.Id, NameAr = d.Gender.NameAr, NameEn = d.Gender.NameEn },
                    BirthDate = d.BirthDate,
                })
                .ToListAsync();

        private async Task<EducationVM> EducationAsync(int id) => new()
        {
            Education = await _uow.DbContext.EmployeeEducations.Where(e => e.EmployeeId == id).OrderByDescending(e => e.StartDate)
                .Select(e => new EducationItemVM
                {
                    Id = e.Id,
                    EducationLevel = new NamedRefVM { Id = e.EducationLevelId, NameAr = e.EducationLevel.NameAr, NameEn = e.EducationLevel.NameEn },
                    Institution = e.Institution,
                    Major = e.Major,
                    StartDate = e.StartDate,
                    EndDate = e.EndDate,
                })
                .ToListAsync(),
            Experience = await _uow.DbContext.EmployeeExperiences.Where(e => e.EmployeeId == id).OrderByDescending(e => e.StartDate)
                .Select(e => new ExperienceItemVM { Id = e.Id, CompanyName = e.CompanyName, JobTitle = e.JobTitle, StartDate = e.StartDate, EndDate = e.EndDate })
                .ToListAsync(),
        };

        private Task<BankAccountVM?> BankAsync(int id) =>
            _uow.DbContext.EmployeeBankAccounts.Where(b => b.EmployeeId == id)
                .Select(b => new BankAccountVM
                {
                    Bank = new NamedRefVM { Id = b.BankId, NameAr = b.Bank.NameAr, NameEn = b.Bank.NameEn },
                    AccountHolderName = b.AccountHolderName,
                    Iban = b.Iban,
                })
                .FirstOrDefaultAsync();

        private static List<IdentityDocumentVM> Masked(List<IdentityDocumentVM> documents)
        {
            foreach (var document in documents)
                document.Number = Mask(document.Number);
            return documents;
        }

        private static BankAccountVM? Masked(BankAccountVM? bank)
        {
            if (bank != null)
                bank.Iban = Mask(bank.Iban)!;
            return bank;
        }

        /// <summary>Only the last characters show, as the file shows numbers in part ("إخفاء جزئي").</summary>
        private static string? Mask(string? number) =>
            number == null || number.Length <= VisibleTail ? number : new string('•', number.Length - VisibleTail) + number[^VisibleTail..];
    }
}
