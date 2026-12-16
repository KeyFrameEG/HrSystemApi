using BLL.Infrastructure.Employees;
using BLL.Infrastructure.Organization;
using BLL.Infrastructure.Settings;
using BLL.MangmentOpreation;
using BLL.Services;
using BLL.ViewModels.Employees;
using DAL;
using DAL.Entities;
using DAL.Entities.Employees;
using Helper.Exceptions;
using Helper.Lookups;
using Helper.Resources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace BLL.Business
{
    /// <summary>
    /// HR edits one section of an employee file at a time (HrEmployee.Edit). The job data is not a section: it
    /// changes only through a job change (P3-A5). Nobody edits their own file; the employee asks through a
    /// data change request. Every change is written to the audit log by the Context.
    /// </summary>
    public class BLL_EmployeeSectionsService : IEmployeeSectionsService
    {
        private readonly IUnitOfWork _uow;
        private readonly IEmployeeFileAccess _access;
        private readonly IEmployeeCountry _countries;
        private readonly IIdentityNumberRules _identityNumbers;
        private readonly IStringLocalizer<SharedResource> _localizer;
        private readonly Dictionary<string, string[]> _errors = [];

        public BLL_EmployeeSectionsService(
            IUnitOfWork uow,
            IEmployeeFileAccess access,
            IEmployeeCountry countries,
            IIdentityNumberRules identityNumbers,
            IStringLocalizer<SharedResource> localizer)
        {
            _uow = uow;
            _access = access;
            _countries = countries;
            _identityNumbers = identityNumbers;
            _localizer = localizer;
        }

        private Context Db => _uow.DbContext;

        public async Task EditSectionAsync(EditSectionVM model)
        {
            var viewer = await _access.OpenAsync(model.EmployeeId);
            if (viewer.IsOwner)
                throw new ConflictException("OwnFileThroughRequest");
            if (!viewer.CanEdit(model.Section))
                throw new ForbiddenException();

            var id = model.EmployeeId;
            var country = await _countries.CountryOnAsync(id, HrSettings.Today);
            await (model.Section switch
            {
                FileSections.Personal => EditPersonalAsync(id, model.Personal!, country),
                FileSections.Identity => EditIdentityAsync(id, model.IdentityDocuments!, country),
                FileSections.Contact => EditContactAsync(id, model.Contact!, country),
                FileSections.Dependents => EditDependentsAsync(id, model.Dependents!, country),
                FileSections.Education => EditEducationAsync(id, model.Education!, country),
                _ => EditBankAsync(id, model.Bank!, country),
            });
            if (_errors.Count > 0)
                throw new InputValidationException(_errors);
            await _uow.SaveChangesAsync();
        }

        private async Task EditPersonalAsync(int id, PersonalEditVM personal, string? country)
        {
            await RefuseUnavailableAsync(personal.GenderId, LookupCategoryKeys.Gender, country, "personal.genderId");
            await RefuseUnavailableAsync(personal.NationalityId, LookupCategoryKeys.Nationality, country, "personal.nationalityId");
            await RefuseUnavailableAsync(personal.MaritalStatusId, LookupCategoryKeys.MaritalStatus, country, "personal.maritalStatusId");
            await RefuseUnavailableAsync(personal.ReligionId, LookupCategoryKeys.Religion, country, "personal.religionId");

            var employee = await Db.Employees.AsTracking().FirstAsync(e => e.Id == id);
            employee.NameAr = personal.NameAr.Trim();
            employee.NameEn = personal.NameEn.Trim();
            employee.GenderId = personal.GenderId;
            employee.BirthDate = personal.BirthDate;
            employee.NationalityId = personal.NationalityId;
            employee.MaritalStatusId = personal.MaritalStatusId;
            employee.ReligionId = personal.ReligionId;
        }

        /// <summary>
        /// Added or corrected; never removed, so an expired document stays as history with its status. A new
        /// document of a type the employee has a current one of replaces it, as renewing on the documents screen.
        /// </summary>
        private async Task EditIdentityAsync(int id, List<IdentityDocumentEditVM> documents, string? country)
        {
            var saved = await Db.EmployeeDocuments.AsTracking().Where(d => d.EmployeeId == id).ToListAsync();
            var typeKeys = await Db.Lookups.Where(l => IdentityNumberRules.IdentityTypes.Contains(l.SystemKey!))
                .ToDictionaryAsync(l => l.Id, l => l.SystemKey!);
            for (var i = 0; i < documents.Count; i++)
            {
                var item = documents[i];
                var field = $"identityDocuments[{i}]";
                var row = item.Id is int rowId ? saved.FirstOrDefault(d => d.Id == rowId && typeKeys.ContainsKey(d.DocumentTypeId)) : new EmployeeDocument { EmployeeId = id };
                if (row == null || !typeKeys.TryGetValue(item.DocumentTypeId, out var typeKey)
                    || !await Db.IsAvailableAsync(item.DocumentTypeId, LookupCategoryKeys.DocumentType, country))
                    Refuse(row == null ? $"{field}.id" : $"{field}.documentTypeId", "InvalidFieldValue");
                else
                    await ApplyIdentityDocumentAsync(row, item, typeKey, country, field);
            }
        }

        private async Task ApplyIdentityDocumentAsync(EmployeeDocument row, IdentityDocumentEditVM item, string typeKey, string? country, string field)
        {
            var number = string.IsNullOrWhiteSpace(item.Number) ? null : item.Number.Trim();
            if (number != null && country != null && await _identityNumbers.RefusalAsync(typeKey, number, country) is string refusal)
                _errors[$"{field}.number"] = [refusal];
            row.DocumentTypeId = item.DocumentTypeId;
            row.Number = number ?? row.Number;
            row.IssueDate = item.IssueDate;
            row.ExpiryDate = item.ExpiryDate;
            if (row.Id != 0)
                return;
            Db.EmployeeDocuments.Add(row);
            var current = await Db.EmployeeDocuments.AsTracking()
                .FirstOrDefaultAsync(d => d.EmployeeId == row.EmployeeId && d.DocumentTypeId == row.DocumentTypeId && d.ReplacedById == null);
            if (current != null)
                current.ReplacedBy = row;
        }

        private async Task EditContactAsync(int id, ContactEditVM contact, string? country)
        {
            var employee = await Db.Employees.AsTracking().FirstAsync(e => e.Id == id);
            employee.WorkPhone = OrgNames.TrimToNull(contact.WorkPhone);
            employee.PersonalEmail = OrgNames.TrimToNull(contact.PersonalEmail);
            employee.PersonalPhone = OrgNames.TrimToNull(contact.PersonalPhone);
            employee.Address = OrgNames.TrimToNull(contact.Address);

            if (contact.EmergencyContacts.Count > 0 && contact.EmergencyContacts.Count(c => c.IsPrimary) != 1)
                Refuse("contact.emergencyContacts", "OnePrimaryEmergencyContact");
            for (var i = 0; i < contact.EmergencyContacts.Count; i++)
                await RefuseUnavailableAsync(contact.EmergencyContacts[i].RelationshipId, LookupCategoryKeys.Relationship, country, $"contact.emergencyContacts[{i}].relationshipId");

            await ReplaceListAsync(Db.EmergencyContacts.Where(c => c.EmployeeId == id), contact.EmergencyContacts, c => c.Id,
                () => new EmergencyContact { EmployeeId = id }, (row, item) =>
                {
                    row.Name = item.Name.Trim();
                    row.RelationshipId = item.RelationshipId;
                    row.Phone = item.Phone.Trim();
                    row.IsPrimary = item.IsPrimary;
                }, "contact.emergencyContacts");
        }

        private async Task EditDependentsAsync(int id, List<DependentEditVM> dependents, string? country)
        {
            for (var i = 0; i < dependents.Count; i++)
            {
                await RefuseUnavailableAsync(dependents[i].RelationshipId, LookupCategoryKeys.Relationship, country, $"dependents[{i}].relationshipId");
                await RefuseUnavailableAsync(dependents[i].GenderId, LookupCategoryKeys.Gender, country, $"dependents[{i}].genderId");
            }
            await ReplaceListAsync(Db.EmployeeDependents.Where(d => d.EmployeeId == id), dependents, d => d.Id,
                () => new EmployeeDependent { EmployeeId = id }, (row, item) =>
                {
                    row.Name = item.Name.Trim();
                    row.RelationshipId = item.RelationshipId;
                    row.GenderId = item.GenderId;
                    row.BirthDate = item.BirthDate;
                }, "dependents");
        }

        private async Task EditEducationAsync(int id, EducationEditVM education, string? country)
        {
            for (var i = 0; i < education.Education.Count; i++)
                await RefuseUnavailableAsync(education.Education[i].EducationLevelId, LookupCategoryKeys.EducationLevel, country, $"education.education[{i}].educationLevelId");

            await ReplaceListAsync(Db.EmployeeEducations.Where(e => e.EmployeeId == id), education.Education, e => e.Id,
                () => new EmployeeEducation { EmployeeId = id }, (row, item) =>
                {
                    row.EducationLevelId = item.EducationLevelId;
                    row.Institution = item.Institution.Trim();
                    row.Major = OrgNames.TrimToNull(item.Major);
                    row.StartDate = item.StartDate;
                    row.EndDate = item.EndDate;
                }, "education.education");
            await ReplaceListAsync(Db.EmployeeExperiences.Where(e => e.EmployeeId == id), education.Experience, e => e.Id,
                () => new EmployeeExperience { EmployeeId = id }, (row, item) =>
                {
                    row.CompanyName = item.CompanyName.Trim();
                    row.JobTitle = item.JobTitle.Trim();
                    row.StartDate = item.StartDate;
                    row.EndDate = item.EndDate;
                }, "education.experience");
        }

        /// <summary>One account per employee; an empty IBAN keeps the saved one, and a first account needs one.</summary>
        private async Task EditBankAsync(int id, BankAccountEditVM bank, string? country)
        {
            await RefuseUnavailableAsync(bank.BankId, LookupCategoryKeys.Bank, country, "bank.bankId");
            var account = await Db.EmployeeBankAccounts.AsTracking().FirstOrDefaultAsync(b => b.EmployeeId == id);
            var iban = string.IsNullOrWhiteSpace(bank.Iban) ? null : bank.Iban.Replace(" ", string.Empty).ToUpperInvariant();
            if (account == null && iban == null)
                Refuse("bank.iban", "FieldRequired");
            if (account == null)
            {
                account = new EmployeeBankAccount { EmployeeId = id };
                Db.EmployeeBankAccounts.Add(account);
            }
            account.BankId = bank.BankId;
            account.AccountHolderName = bank.AccountHolderName.Trim();
            account.Iban = iban ?? account.Iban;
        }

        /// <summary>The list becomes the sent one: an item with an id updates that row, one without adds a row, and a row left out is removed (soft delete).</summary>
        private async Task ReplaceListAsync<TEntity, TItem>(IQueryable<TEntity> saved, List<TItem> items, Func<TItem, int?> idOf,
            Func<TEntity> create, Action<TEntity, TItem> apply, string field) where TEntity : BaseEntity
        {
            var rows = await saved.AsTracking().ToListAsync();
            var keptIds = items.Select(idOf).OfType<int>().ToHashSet();
            if (keptIds.Any(keptId => rows.All(r => r.Id != keptId)))
            {
                Refuse(field, "InvalidFieldValue");
                return;
            }

            foreach (var item in items)
            {
                var row = idOf(item) is int rowId ? rows.First(r => r.Id == rowId) : create();
                apply(row, item);
                if (row.Id == 0)
                    Db.Add(row);
            }
            foreach (var removed in rows.Where(r => !keptIds.Contains(r.Id)))
                removed.IsDeleted = true;
        }

        private async Task RefuseUnavailableAsync(int? lookupId, string category, string? country, string field)
        {
            if (lookupId is int id && !await Db.IsAvailableAsync(id, category, country))
                Refuse(field, "InvalidFieldValue");
        }

        private void Refuse(string field, string messageKey) => _errors[field] = [_localizer[messageKey]];
    }
}
