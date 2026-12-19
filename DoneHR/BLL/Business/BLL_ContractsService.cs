using BLL.Infrastructure.Employees;
using BLL.Infrastructure.Files;
using BLL.Infrastructure.Settings;
using BLL.MangmentOpreation;
using BLL.Services;
using BLL.ViewModels.Employees;
using DAL.Entities.Employees;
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
    /// Contracts (screens ش06 and ش07). A holder of HrContract.List sees the contracts of the employees in
    /// their scope; HrContract.Manage adds, edits, and renews them for an employee in service, never in one's
    /// own file. A contract is a chain of versions: a draft or one awaiting signature is edited as it is, a
    /// signed version is amended or renewed by a new version and stays as it was. Two contracts of an
    /// employee may not cover the same day; a draft does not count until it moves on.
    /// </summary>
    public class BLL_ContractsService : IContractsService
    {
        private readonly IUnitOfWork _uow;
        private readonly IEmployeeScope _scope;
        private readonly IEmployeeCountry _country;
        private readonly IFieldGroupFilter _fieldGroups;
        private readonly IFileStore _files;
        private readonly ICurrentUser _currentUser;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public BLL_ContractsService(
            IUnitOfWork uow,
            IEmployeeScope scope,
            IEmployeeCountry country,
            IFieldGroupFilter fieldGroups,
            IFileStore files,
            ICurrentUser currentUser,
            IStringLocalizer<SharedResource> localizer)
        {
            _uow = uow;
            _scope = scope;
            _country = country;
            _fieldGroups = fieldGroups;
            _files = files;
            _currentUser = currentUser;
            _localizer = localizer;
        }

        public async Task<(List<ContractVM> Contracts, int TotalCount)> GetContractsAsync(GetContractsVM model)
        {
            var today = HrSettings.Today;
            var contracts = Filtered((await VisibleAsync(model.EmployeeId)).Latest(_uow.DbContext), model, today);
            var total = await contracts.CountAsync();
            var page = await WithDetails(contracts)
                .OrderBy(c => c.EndDate == null).ThenBy(c => c.EndDate).ThenByDescending(c => c.Id)
                .Skip((model.PageNumber - 1) * model.PageSize).Take(model.PageSize)
                .ToListAsync();
            return (await ToViewAsync(page, today), total);
        }

        /// <summary>Every version of the contract the given version belongs to, the first one first.</summary>
        public async Task<List<ContractVM>> GetVersionsAsync(GetContractVersionsVM model)
        {
            var found = await _uow.DbContext.EmployeeContracts.Where(c => c.Id == model.Id)
                .Select(c => new { ContractId = c.FirstVersionId ?? c.Id, c.EmployeeId })
                .FirstOrDefaultAsync() ?? throw new NotFoundException();
            if (!await _scope.CanViewAsync(found.EmployeeId))
                throw new NotFoundException();

            var versions = await WithDetails(_uow.DbContext.EmployeeContracts.Where(c => (c.FirstVersionId ?? c.Id) == found.ContractId))
                .OrderBy(c => c.Version)
                .ToListAsync();
            return await ToViewAsync(versions, HrSettings.Today);
        }

        public async Task<ContractVM> AddContractAsync(AddContractVM model)
        {
            var hireDate = await EditableHireDateAsync(model.EmployeeId);
            var contract = new EmployeeContract { EmployeeId = model.EmployeeId, Change = ContractChange.Original };
            await CheckTermsAsync(contract, model, hireDate, previous: null);
            SetTerms(contract, model);
            return await SaveAsync(contract, model.File, previous: null);
        }

        /// <summary>A draft or one awaiting signature changes as it is; a signed version that has not ended is amended by a new version.</summary>
        public async Task<ContractVM> EditContractAsync(EditContractVM model)
        {
            var (version, hireDate) = await ChangeableAsync(model.Id);
            if (version.Status is ContractStatus.Draft or ContractStatus.AwaitingSignature)
            {
                var previous = version.PreviousVersionId is int previousId
                    ? await _uow.DbContext.EmployeeContracts.AsTracking().FirstAsync(c => c.Id == previousId)
                    : null;
                await CheckTermsAsync(version, model, hireDate, previous);
                SetTerms(version, model);
                return await SaveAsync(version, model.File, previous);
            }

            if (ContractQueries.StatusOn(version.Status, version.EndDate, HrSettings.Today) == ContractStatus.Ended)
                throw new ConflictException("ContractEnded");
            return await AddNextVersionAsync(version, ContractChange.Amendment, model, hireDate);
        }

        /// <summary>A signed version with an end date, ended or not, is followed by a renewal that starts after that end.</summary>
        public async Task<ContractVM> RenewContractAsync(RenewContractVM model)
        {
            var (version, hireDate) = await ChangeableAsync(model.Id);
            if (version.Status != ContractStatus.Active)
                throw new ConflictException("ContractNotSigned");
            if (version.EndDate == null)
                throw new ConflictException("ContractHasNoEnd");
            return await AddNextVersionAsync(version, ContractChange.Renewal, model, hireDate);
        }

        private async Task<ContractVM> AddNextVersionAsync(EmployeeContract version, ContractChange change, ContractDataVM model, DateOnly hireDate)
        {
            var next = new EmployeeContract
            {
                EmployeeId = version.EmployeeId,
                Change = change,
                Version = version.Version + 1,
                FirstVersionId = version.FirstVersionId ?? version.Id,
                PreviousVersionId = version.Id,
                PayTerms = version.PayTerms,
            };
            await CheckTermsAsync(next, model, hireDate, version);
            SetTerms(next, model);
            return await SaveAsync(next, model.File, version);
        }

        /// <summary>HrContract.List within the scope: all of it, or one employee in it (404 outside it).</summary>
        private async Task<IQueryable<EmployeeContract>> VisibleAsync(int? employeeId)
        {
            var contracts = _uow.DbContext.EmployeeContracts;
            if (employeeId == null)
                return contracts.Where(c => _scope.Employees().Any(e => e.Id == c.EmployeeId));
            if (!await _scope.CanViewAsync(employeeId.Value))
                throw new NotFoundException();
            return contracts.Where(c => c.EmployeeId == employeeId);
        }

        private IQueryable<EmployeeContract> Filtered(IQueryable<EmployeeContract> contracts, GetContractsVM model, DateOnly today)
        {
            if (model.DepartmentId is int departmentId)
                contracts = InDepartment(contracts, departmentId, today);
            if (model.ExpiresWithinDays is int days)
            {
                var limit = today.AddDays(days);
                contracts = contracts.Where(c => c.EndDate >= today && c.EndDate <= limit);
            }
            if (model.Status != null)
                contracts = contracts.WithStatus(Enum.Parse<ContractStatus>(model.Status), today);
            if (string.IsNullOrWhiteSpace(model.Search))
                return contracts;

            var search = model.Search.Trim();
            var searchName = SearchText.Normalize(search);
            return contracts.Where(c => c.Employee.SearchName.Contains(searchName) || c.Employee.Code.Contains(search));
        }

        /// <summary>Contracts of the employees whose current job record is in the department.</summary>
        private IQueryable<EmployeeContract> InDepartment(IQueryable<EmployeeContract> contracts, int departmentId, DateOnly today)
        {
            var context = _uow.DbContext;
            var employeeIds = context.EmployeeJobRecords.Where(j => j.DepartmentId == departmentId).Current(context, today).Select(j => j.EmployeeId);
            return contracts.Where(c => employeeIds.Contains(c.EmployeeId));
        }

        /// <summary>The version to change, tracked: it must be the latest of its contract (409 names the latest).</summary>
        private async Task<(EmployeeContract Version, DateOnly HireDate)> ChangeableAsync(int id)
        {
            var context = _uow.DbContext;
            var version = await context.EmployeeContracts.AsTracking().FirstOrDefaultAsync(c => c.Id == id)
                ?? throw new NotFoundException();
            var hireDate = await EditableHireDateAsync(version.EmployeeId);
            var contractId = version.FirstVersionId ?? version.Id;
            var latestId = await context.EmployeeContracts.Where(c => (c.FirstVersionId ?? c.Id) == contractId)
                .Latest(context).Select(c => c.Id).FirstAsync();
            if (latestId != id)
                throw new ConflictException("ContractNotLatest", new { id = latestId });
            return (version, hireDate);
        }

        /// <summary>The hire date of an employee whose contracts may change: in the scope, not one's own, and in service.</summary>
        private async Task<DateOnly> EditableHireDateAsync(int employeeId)
        {
            await _scope.RefuseChangeAsync(employeeId);
            var employee = await _uow.DbContext.Employees.Where(e => e.Id == employeeId)
                .Select(e => new { e.HireDate, e.ServiceStatus }).SingleAsync();
            if (!ServiceStatuses.InService.Contains(employee.ServiceStatus))
                throw new ConflictException("ContractNotInService");
            return employee.HireDate;
        }

        /// <summary>The type for the branch's country and its end rule, a start from the hire date and after the term a renewal follows, and no other contract on the same days.</summary>
        private async Task CheckTermsAsync(EmployeeContract contract, ContractDataVM data, DateOnly hireDate, EmployeeContract? previous)
        {
            var context = _uow.DbContext;
            var country = await _country.CountryOnAsync(contract.EmployeeId, HrSettings.Today);
            if (!await context.IsAvailableAsync(data.ContractTypeId, LookupCategoryKeys.ContractType, country))
                throw Invalid("contractTypeId", "ContractTypeNotAvailable");
            var typeKey = await context.Lookups.Where(l => l.Id == data.ContractTypeId).Select(l => l.SystemKey).FirstAsync();
            if (BLL_HiringService.ContractEndRefusal(typeKey, data.EndDate) is string refusal)
                throw Invalid("endDate", refusal);

            var start = data.StartDate!.Value;
            if (start < hireDate)
                throw Invalid("startDate", "ContractBeforeHire");
            if (await FloorAsync(contract.Change, previous) is DateOnly floor && start <= floor)
                throw Invalid("startDate", "ContractStartsAfterPrevious");
            await RefuseOverlapAsync(contract, start, data.EndDate);
        }

        /// <summary>
        /// The date a version must start after: the end of the version a renewal follows. An amendment keeps
        /// the floor of the term it amends; the first version of a contract has none.
        /// </summary>
        private async Task<DateOnly?> FloorAsync(ContractChange change, EmployeeContract? previous)
        {
            while (change == ContractChange.Amendment && previous != null)
            {
                change = previous.Change;
                previous = previous.PreviousVersionId is int id
                    ? await _uow.DbContext.EmployeeContracts.FirstAsync(c => c.Id == id)
                    : null;
            }
            return change == ContractChange.Renewal ? previous?.EndDate : null;
        }

        private async Task RefuseOverlapAsync(EmployeeContract contract, DateOnly start, DateOnly? end)
        {
            var contractId = contract.FirstVersionId ?? contract.Id;
            var last = end ?? DateOnly.MaxValue;
            var clash = await _uow.DbContext.EmployeeContracts
                .Where(c => c.EmployeeId == contract.EmployeeId && c.Status != ContractStatus.Draft && (c.FirstVersionId ?? c.Id) != contractId
                    && c.StartDate <= last && (c.EndDate == null || c.EndDate >= start))
                .Select(c => (int?)(c.FirstVersionId ?? c.Id))
                .FirstOrDefaultAsync();
            if (clash != null)
                throw new ConflictException("ContractOverlaps", new { contractId = clash });
        }

        /// <summary>The pay terms are written only by who sees them (403 otherwise); without the permission they stay as they were.</summary>
        private void SetTerms(EmployeeContract contract, ContractDataVM data)
        {
            var canWritePay = _currentUser.IsSystemAdmin || _currentUser.HasAnyPermission(Permission.HrPackage.View);
            if (data.PayTerms != null && !canWritePay)
                throw new ForbiddenException();
            if (canWritePay)
                contract.PayTerms = string.IsNullOrWhiteSpace(data.PayTerms) ? null : data.PayTerms.Trim();

            contract.ContractTypeId = data.ContractTypeId;
            contract.StartDate = data.StartDate!.Value;
            contract.EndDate = data.EndDate;
            contract.ProbationDays = data.ProbationDays;
            contract.NoticeDays = data.NoticeDays;
            contract.WeeklyHours = data.WeeklyHours;
            contract.Status = data.Status == null ? ContractStatus.Draft : Enum.Parse<ContractStatus>(data.Status);
        }

        /// <summary>The version, then its file, in one transaction; a signed amendment ends the version it amends.</summary>
        private async Task<ContractVM> SaveAsync(EmployeeContract contract, IFormFile? file, EmployeeContract? previous)
        {
            await _uow.InTransactionAsync(async () =>
            {
                if (contract.Id == 0)
                    _uow.DbContext.EmployeeContracts.Add(contract);
                if (previous != null && contract.Change == ContractChange.Amendment && contract.Status == ContractStatus.Active)
                    previous.Status = ContractStatus.Ended;
                await _uow.SaveChangesAsync();
                if (file != null)
                    contract.File = await _files.AddAsync(new FileUpload(file, UploadKind.Document, FileArea.EmployeeContracts, contract.EmployeeId));
                await _uow.SaveChangesAsync();
            });

            var saved = await WithDetails(_uow.DbContext.EmployeeContracts.Where(c => c.Id == contract.Id)).SingleAsync();
            return (await ToViewAsync([saved], HrSettings.Today)).Single();
        }

        private static IQueryable<EmployeeContract> WithDetails(IQueryable<EmployeeContract> contracts) =>
            contracts.Include(c => c.Employee).Include(c => c.ContractType).Include(c => c.File);

        private async Task<List<ContractVM>> ToViewAsync(List<EmployeeContract> contracts, DateOnly today)
        {
            var views = new List<ContractVM>();
            foreach (var contract in contracts)
            {
                var view = ToView(contract, today);
                await _fieldGroups.ApplyAsync(view, contract.EmployeeId);
                views.Add(view);
            }
            return views;
        }

        private static ContractVM ToView(EmployeeContract c, DateOnly today) => new()
        {
            Id = c.Id,
            ContractId = c.FirstVersionId ?? c.Id,
            Version = c.Version,
            Change = c.Change.ToString(),
            Employee = new NamedRefVM { Id = c.EmployeeId, Code = c.Employee.Code, NameAr = c.Employee.NameAr, NameEn = c.Employee.NameEn },
            ContractType = new NamedRefVM { Id = c.ContractTypeId, NameAr = c.ContractType.NameAr, NameEn = c.ContractType.NameEn },
            StartDate = c.StartDate,
            EndDate = c.EndDate,
            DaysLeft = c.EndDate >= today ? c.EndDate.Value.DayNumber - today.DayNumber : null,
            ProbationDays = c.ProbationDays,
            NoticeDays = c.NoticeDays,
            WeeklyHours = c.WeeklyHours,
            PayTerms = c.PayTerms,
            Status = ContractQueries.StatusOn(c.Status, c.EndDate, today).ToString(),
            FileName = c.File?.StoredName,
            FileOriginalName = c.File?.OriginalName,
            CreatedAt = c.CreatedAt,
        };

        private InputValidationException Invalid(string field, string messageKey) =>
            new(new Dictionary<string, string[]> { [field] = [_localizer[messageKey]] });
    }
}
