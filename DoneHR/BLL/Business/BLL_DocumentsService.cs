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
using Helper.Lookups;
using Helper.Resources;
using Helper.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace BLL.Business
{
    /// <summary>
    /// Employee documents (screen ش09). A holder of HrDocument.List sees the documents of the employees in
    /// their scope; anyone else only their own. Adding or renewing one needs HrDocument.Manage on an employee
    /// in scope, never one's own file. Renewing adds a new document and keeps the old one as history; an
    /// identity type has one current document per employee. The status follows the dates and
    /// Alerts.DocumentExpiryDays.
    /// </summary>
    public class BLL_DocumentsService : IDocumentsService
    {
        private readonly IUnitOfWork _uow;
        private readonly IEmployeeScope _scope;
        private readonly IEmployeeCountry _country;
        private readonly IIdentityNumberRules _identityNumbers;
        private readonly IFieldGroupFilter _fieldGroups;
        private readonly IFileStore _files;
        private readonly IHrSettings _settings;
        private readonly ICurrentUser _currentUser;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public BLL_DocumentsService(
            IUnitOfWork uow,
            IEmployeeScope scope,
            IEmployeeCountry country,
            IIdentityNumberRules identityNumbers,
            IFieldGroupFilter fieldGroups,
            IFileStore files,
            IHrSettings settings,
            ICurrentUser currentUser,
            IStringLocalizer<SharedResource> localizer)
        {
            _uow = uow;
            _scope = scope;
            _country = country;
            _identityNumbers = identityNumbers;
            _fieldGroups = fieldGroups;
            _files = files;
            _settings = settings;
            _currentUser = currentUser;
            _localizer = localizer;
        }

        public async Task<(DocumentsPageVM Page, int TotalCount)> GetDocumentsAsync(GetDocumentsVM model)
        {
            var today = HrSettings.Today;
            var alertDays = await AlertDaysAsync();
            var states = (await FilteredAsync(model)).States(_uow.DbContext);
            var current = states.Where(s => s.ReplacedById == null);
            var counts = await CountsAsync(current, today, alertDays);

            var listed = model.IncludeReplaced ? states : current;
            if (model.Status != null)
                listed = listed.WithStatus(model.Status, today, alertDays);
            var total = await listed.CountAsync();
            var page = await listed
                .OrderBy(s => s.ExpiryDate == null).ThenBy(s => s.ExpiryDate).ThenByDescending(s => s.Id)
                .Skip((model.PageNumber - 1) * model.PageSize).Take(model.PageSize)
                .ToListAsync();
            return (new DocumentsPageVM { Counts = counts, Documents = await ToViewAsync(page, today, alertDays) }, total);
        }

        /// <summary>Current documents in scope that expire within the days or have expired, soonest first.</summary>
        public async Task<List<DocumentVM>> GetExpiringAsync(GetExpiringVM model)
        {
            var today = HrSettings.Today;
            var alertDays = await AlertDaysAsync();
            var limit = today.AddDays(model.Days ?? alertDays);
            var expiring = await (await VisibleDocumentsAsync(null)).States(_uow.DbContext)
                .Where(s => s.ReplacedById == null && !s.Missing && s.ExpiryDate <= limit)
                .OrderBy(s => s.ExpiryDate).ThenBy(s => s.Id)
                .ToListAsync();
            return await ToViewAsync(expiring, today, alertDays);
        }

        public async Task<DocumentVM> AddDocumentAsync(AddDocumentVM model)
        {
            await RefuseEditAsync(model.EmployeeId);
            var country = await _country.CountryOnAsync(model.EmployeeId, HrSettings.Today);
            if (!await _uow.DbContext.IsAvailableAsync(model.DocumentTypeId, LookupCategoryKeys.DocumentType, country))
                throw Invalid("documentTypeId", "DocumentTypeNotAvailable");

            var typeKey = await TypeKeyAsync(model.DocumentTypeId);
            if (IsIdentity(typeKey) && await CurrentOfTypeAsync(model.EmployeeId, model.DocumentTypeId) is int currentId)
                throw new ConflictException("DocumentTypeHasCurrent", new { id = currentId });

            var document = await NewDocumentAsync(model.EmployeeId, model.DocumentTypeId, typeKey, country, model);
            return await SaveAsync(document, model.File, replaced: null);
        }

        public async Task<DocumentVM> ReplaceDocumentAsync(ReplaceDocumentVM model)
        {
            var old = await _uow.DbContext.EmployeeDocuments.AsTracking().FirstOrDefaultAsync(d => d.Id == model.Id)
                ?? throw new NotFoundException();
            await RefuseEditAsync(old.EmployeeId);
            if (old.ReplacedById != null)
                throw new ConflictException("DocumentAlreadyReplaced", new { id = old.ReplacedById });

            var country = await _country.CountryOnAsync(old.EmployeeId, HrSettings.Today);
            var document = await NewDocumentAsync(old.EmployeeId, old.DocumentTypeId, await TypeKeyAsync(old.DocumentTypeId), country, model);
            return await SaveAsync(document, model.File, old);
        }

        private async Task<IQueryable<EmployeeDocument>> FilteredAsync(GetDocumentsVM model)
        {
            var documents = await VisibleDocumentsAsync(model.EmployeeId);
            if (model.DocumentTypeId != null)
                documents = documents.Where(d => d.DocumentTypeId == model.DocumentTypeId);
            if (string.IsNullOrWhiteSpace(model.Search))
                return documents;

            var search = model.Search.Trim();
            var searchName = SearchText.Normalize(search);
            return documents.Where(d => d.Employee.SearchName.Contains(searchName) || d.Employee.Code.Contains(search));
        }

        private static async Task<DocumentCountsVM> CountsAsync(IQueryable<DocumentState> current, DateOnly today, int alertDays) => new()
        {
            Valid = await current.WithStatus(DocumentStatuses.Valid, today, alertDays).CountAsync(),
            ExpiringSoon = await current.WithStatus(DocumentStatuses.ExpiringSoon, today, alertDays).CountAsync(),
            Expired = await current.WithStatus(DocumentStatuses.Expired, today, alertDays).CountAsync(),
            MissingData = await current.WithStatus(DocumentStatuses.MissingData, today, alertDays).CountAsync(),
        };

        /// <summary>HrDocument.List: the employees in scope (one of them: 404 when outside it); otherwise the user's own documents only.</summary>
        private async Task<IQueryable<EmployeeDocument>> VisibleDocumentsAsync(int? employeeId)
        {
            var documents = _uow.DbContext.EmployeeDocuments;
            if (_currentUser.HasAnyPermission(Permission.HrDocument.List))
            {
                if (employeeId == null)
                    return documents.Where(d => _scope.Employees().Any(e => e.Id == d.EmployeeId));
                if (!await _scope.CanViewAsync(employeeId.Value))
                    throw new NotFoundException();
                return documents.Where(d => d.EmployeeId == employeeId);
            }

            var own = await _scope.OwnEmployeeIdAsync();
            if (own == null || (employeeId != null && employeeId != own))
                throw new NotFoundException();
            return documents.Where(d => d.EmployeeId == own);
        }

        /// <summary>Outside the scope: 404; the user's own file is changed through a request.</summary>
        private async Task RefuseEditAsync(int employeeId)
        {
            if (!await _scope.CanViewAsync(employeeId))
                throw new NotFoundException();
            if (await _scope.OwnEmployeeIdAsync() == employeeId)
                throw new ConflictException("OwnFileThroughRequest");
        }

        private async Task<EmployeeDocument> NewDocumentAsync(int employeeId, int typeId, string? typeKey, string? country, DocumentDataVM data)
        {
            var number = string.IsNullOrWhiteSpace(data.Number) ? null : data.Number.Trim();
            if (number != null && typeKey != null && country != null && await _identityNumbers.RefusalAsync(typeKey, number, country) is string refusal)
                throw new InputValidationException(new Dictionary<string, string[]> { ["number"] = [refusal] });
            return new EmployeeDocument
            {
                EmployeeId = employeeId,
                DocumentTypeId = typeId,
                Number = number,
                IssueDate = data.IssueDate,
                ExpiryDate = data.ExpiryDate,
                Notes = string.IsNullOrWhiteSpace(data.Notes) ? null : data.Notes.Trim(),
            };
        }

        /// <summary>The document, then the link from the one it replaces, then its file last, so a refused file leaves nothing.</summary>
        private async Task<DocumentVM> SaveAsync(EmployeeDocument document, IFormFile? file, EmployeeDocument? replaced)
        {
            await _uow.InTransactionAsync(async () =>
            {
                _uow.DbContext.EmployeeDocuments.Add(document);
                await _uow.SaveChangesAsync();
                if (replaced != null)
                    replaced.ReplacedById = document.Id;
                if (file != null)
                    document.File = await _files.AddAsync(new FileUpload(file, UploadKind.Document, FileArea.EmployeeDocuments, document.EmployeeId));
                await _uow.SaveChangesAsync();
            });

            var saved = await _uow.DbContext.EmployeeDocuments.Where(d => d.Id == document.Id).States(_uow.DbContext).ToListAsync();
            return (await ToViewAsync(saved, HrSettings.Today, await AlertDaysAsync())).Single();
        }

        /// <summary>The status of the day; numbers in part, and an identity number only to who sees the identity group.</summary>
        private async Task<List<DocumentVM>> ToViewAsync(List<DocumentState> states, DateOnly today, int alertDays)
        {
            var documents = new List<DocumentVM>();
            foreach (var state in states)
            {
                documents.Add(new DocumentVM
                {
                    Id = state.Id,
                    Employee = new NamedRefVM { Id = state.EmployeeId, Code = state.EmployeeCode, NameAr = state.EmployeeNameAr, NameEn = state.EmployeeNameEn },
                    DocumentType = new NamedRefVM { Id = state.DocumentTypeId, NameAr = state.TypeNameAr, NameEn = state.TypeNameEn },
                    IsIdentity = state.IsIdentity,
                    Number = NumberMask.Partial(await VisibleNumberAsync(state)),
                    IssueDate = state.IssueDate,
                    ExpiryDate = state.ExpiryDate,
                    Notes = state.Notes,
                    Status = state.StatusOn(today, alertDays),
                    FileName = state.FileName,
                    FileOriginalName = state.FileOriginalName,
                    ReplacedById = state.ReplacedById,
                    Replaces = state.Replaces,
                    CreatedAt = state.CreatedAt,
                });
            }
            return documents;
        }

        private async Task<string?> VisibleNumberAsync(DocumentState state)
        {
            if (!state.IsIdentity)
                return state.Number;
            var identity = new IdentityNumberVM { Number = state.Number };
            await _fieldGroups.ApplyAsync(identity, state.EmployeeId);
            return identity.Number;
        }

        private Task<int?> CurrentOfTypeAsync(int employeeId, int typeId) =>
            _uow.DbContext.EmployeeDocuments.Where(d => d.EmployeeId == employeeId && d.DocumentTypeId == typeId && d.ReplacedById == null)
                .Select(d => (int?)d.Id).FirstOrDefaultAsync();

        private Task<string?> TypeKeyAsync(int typeId) =>
            _uow.DbContext.Lookups.Where(l => l.Id == typeId).Select(l => l.SystemKey).FirstAsync();

        private static bool IsIdentity(string? typeKey) => typeKey != null && IdentityNumberRules.IdentityTypes.Contains(typeKey);

        private async Task<int> AlertDaysAsync() => int.Parse(await _settings.GetAsync(SettingKeys.DocumentExpiryDays));

        private InputValidationException Invalid(string field, string messageKey) =>
            new(new Dictionary<string, string[]> { [field] = [_localizer[messageKey]] });
    }
}
