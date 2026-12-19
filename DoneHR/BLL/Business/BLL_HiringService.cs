using BLL.Infrastructure.Auth;
using BLL.Infrastructure.Employees;
using BLL.Infrastructure.Files;
using BLL.Infrastructure.Organization;
using BLL.Infrastructure.Settings;
using BLL.MangmentOpreation;
using BLL.Services;
using BLL.ViewModels.Employees;
using BLL.ViewModels.Users;
using DAL.Entities.Employees;
using DAL.Entities.Identity;
using DAL.Seeder;
using Helper;
using Helper.Auth;
using Helper.Exceptions;
using Helper.Lookups;
using Helper.Resources;
using Helper.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace BLL.Business
{
    /// <summary>
    /// Creating an employee (screen ش03) without ever making a second file for one person: an account that
    /// has a file, or a new account's email that belongs to an account, is refused with what exists. The
    /// save runs in one transaction under the structure lock, so the chosen records stay active and two
    /// saves cannot both take a position's last place; a retry with the same RequestId returns the
    /// employee already made.
    /// </summary>
    public class BLL_HiringService : IHiringService
    {
        private const int PickerSize = 20;

        public static readonly ServiceStatus[] StartStatuses = [ServiceStatus.Onboarding, ServiceStatus.Probation, ServiceStatus.Active];

        /// <summary>A new joiner gets an onboarding checklist; an employee saved as Active is already working (a file registered late).</summary>
        private static readonly string[] OnboardingStatuses = [nameof(ServiceStatus.Onboarding), nameof(ServiceStatus.Probation)];

        private readonly IUnitOfWork _uow;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IUsersService _users;
        private readonly IEmployeeCodes _codes;
        private readonly IJobRecordRules _jobRules;
        private readonly IHeadcountRule _headcount;
        private readonly IHrSettings _settings;
        private readonly IFileStore _files;
        private readonly ISessionRevocation _sessions;
        private readonly ICurrentUser _currentUser;
        private readonly IOnboardingChecklists _onboarding;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public BLL_HiringService(
            IUnitOfWork uow,
            UserManager<ApplicationUser> userManager,
            IUsersService users,
            IEmployeeCodes codes,
            IJobRecordRules jobRules,
            IHeadcountRule headcount,
            IHrSettings settings,
            IFileStore files,
            ISessionRevocation sessions,
            ICurrentUser currentUser,
            IOnboardingChecklists onboarding,
            IStringLocalizer<SharedResource> localizer)
        {
            _uow = uow;
            _userManager = userManager;
            _users = users;
            _codes = codes;
            _jobRules = jobRules;
            _headcount = headcount;
            _settings = settings;
            _files = files;
            _sessions = sessions;
            _currentUser = currentUser;
            _onboarding = onboarding;
            _localizer = localizer;
        }

        /// <summary>Active accounts by part of the name (Arabic spelling ignored), the user name, or the email.</summary>
        public async Task<List<AccountOptionVM>> GetAccountPickerAsync(GetAccountPickerVM model)
        {
            var search = model.Search.Trim();
            var searchName = SearchText.Normalize(search);
            return await ToAccountOptions(_uow.DbContext.Users.Where(u => u.IsActive
                    && (u.SearchName.Contains(searchName) || u.UserName!.Contains(search) || u.Email!.Contains(search))))
                .OrderBy(a => a.NameAr)
                .Take(PickerSize)
                .ToListAsync();
        }

        /// <summary>Employees in service today by part of the name or the code; CompanyId keeps those working for it.</summary>
        public async Task<List<ManagerOptionVM>> GetManagerPickerAsync(GetManagerPickerVM model)
        {
            var search = model.Search.Trim();
            var searchName = SearchText.Normalize(search);
            var jobs = _uow.DbContext.EmployeeJobRecords.InForce(HrSettings.Today)
                .Where(j => j.Employee.SearchName.Contains(searchName) || j.Employee.Code.Contains(search));
            if (model.CompanyId != null)
                jobs = jobs.Where(j => j.CompanyId == model.CompanyId);

            return await jobs
                .OrderBy(j => j.Employee.NameAr)
                .Take(PickerSize)
                .Select(j => new ManagerOptionVM
                {
                    Id = j.EmployeeId,
                    Code = j.Employee.Code,
                    NameAr = j.Employee.NameAr,
                    NameEn = j.Employee.NameEn,
                    PositionNameAr = j.Position.NameAr,
                    PositionNameEn = j.Position.NameEn,
                    DepartmentNameAr = j.Department.NameAr,
                    DepartmentNameEn = j.Department.NameEn,
                })
                .ToListAsync();
        }

        /// <summary>The account of the id or the email, and its file when it has one (scenario 1). An unknown id is 404.</summary>
        public async Task<PersonCheckVM> CheckPersonAsync(CheckPersonVM model)
        {
            var account = model.UserId != null
                ? await ToAccountOptions(_uow.DbContext.Users.Where(u => u.Id == model.UserId)).FirstOrDefaultAsync() ?? throw new NotFoundException()
                : await AccountByEmailAsync(model.Email!);
            return new PersonCheckVM
            {
                Account = account,
                Employee = account?.EmployeeId is int employeeId ? await ExistingEmployeeAsync(employeeId) : null,
            };
        }

        public async Task<CreateOptionsVM> GetCreateOptionsAsync()
        {
            var probationDays = new List<CountryProbationVM>();
            foreach (var country in Countries.All)
                probationDays.Add(new CountryProbationVM { Country = country, Days = int.Parse(await _settings.GetForCountryAsync(SettingKeys.ProbationDays, country)) });

            return new CreateOptionsVM
            {
                StartStatuses = [.. StartStatuses.Select(s => s.ToString())],
                RequiredFields = [.. await _settings.GetListAsync(SettingKeys.HiringRequiredFields)],
                AllowDrafts = await _settings.GetBoolAsync(SettingKeys.HiringAllowDrafts),
                CodePattern = await _settings.GetAsync(SettingKeys.EmployeeCodePattern),
                HeadcountOverflow = await _settings.GetAsync(SettingKeys.HeadcountOverflow),
                ProbationDays = probationDays,
                CanGrantRoles = _currentUser.HasAnyPermission(Permission.HrUsers.Manage),
            };
        }

        public async Task<(EmployeeCreatedVM Employee, bool OverHeadcount)> CreateEmployeeAsync(CreateEmployeeVM model)
        {
            var required = (await _settings.GetListAsync(SettingKeys.HiringRequiredFields)).ToHashSet();
            RefuseMissing(model, required);

            int? employeeId = null;
            var overHeadcount = false;
            var checklistMade = false;
            await _uow.InTransactionAsync(async () =>
            {
                await OrgStructureLock.AcquireAsync(_uow);
                employeeId = await EmployeeIdOfRequestAsync(model.RequestId);
                if (employeeId != null)
                    return;

                var person = await PersonAsync(model);
                var hire = await HireAsync(model, required);
                overHeadcount = await _headcount.CheckAsync(await HoldersAsync(hire.Record.PositionId) + 1, hire.ApprovedHeadcount);
                var roleIds = await AccountRoleIdsAsync(model, hire.SuggestedRoleId);
                employeeId = await SaveEmployeeAsync(model, person, hire);
                await SaveAccountAsync(model, person, employeeId.Value, roleIds);
                await RemoveDraftAsync(model.DraftId);
                await SaveContractFileAsync(model, hire.Contract, employeeId.Value);
                if (OnboardingStatuses.Contains(model.StartStatus!))
                    checklistMade = await _onboarding.CreateAsync(employeeId.Value, model.HireDate!.Value, model.ManagerEmployeeId);
            });
            if (checklistMade)
                await _onboarding.NotifyOwnersAsync(employeeId!.Value);
            return (await SummaryAsync(employeeId!.Value), overHeadcount);
        }

        private sealed record Person(string? UserId, string NameAr, string NameEn);

        private sealed record Hire(EmployeeJobRecord Record, int ApprovedHeadcount, string? SuggestedRoleId, DateOnly? ProbationEndDate, EmployeeContract? Contract);

        /// <summary>The fields Hiring.RequiredFields makes required; the cost center is checked after the department's is taken.</summary>
        private void RefuseMissing(CreateEmployeeVM model, HashSet<string> required)
        {
            var errors = new Dictionary<string, string[]>();
            void Require(string field, string key, bool missing)
            {
                if (required.Contains(field) && missing)
                    errors[key] = [_localizer["FieldRequired"]];
            }

            Require(HiringFields.Phone, "phone", string.IsNullOrWhiteSpace(model.Phone));
            Require(HiringFields.LineManager, "noManagerReason", model.ManagerEmployeeId == null && string.IsNullOrWhiteSpace(model.NoManagerReason));
            Require(HiringFields.EmploymentType, "employmentTypeId", model.EmploymentTypeId == null);
            Require(HiringFields.FirstContract, "contractTypeId", model.ContractTypeId == null);
            if (errors.Count > 0)
                throw new InputValidationException(errors);
        }

        /// <summary>The account to link (active, without a file) or the new account's names; a person with a file is a conflict that points to it.</summary>
        private async Task<Person> PersonAsync(CreateEmployeeVM model)
        {
            if (model.UserId == null)
            {
                var existing = await AccountByEmailAsync(model.Email!);
                if (existing?.EmployeeId is int fileId)
                    throw new ConflictException("PersonHasEmployee", await ExistingEmployeeAsync(fileId));
                if (existing != null)
                    throw new ConflictException("EmailHasAccount", existing);
                return new Person(null, model.NameAr!.Trim(), model.NameEn!.Trim());
            }

            var account = await ToAccountOptions(_uow.DbContext.Users.Where(u => u.Id == model.UserId && u.IsActive)).FirstOrDefaultAsync()
                ?? throw Invalid("userId", "AccountNotAvailable");
            if (account.EmployeeId is int employeeId)
                throw new ConflictException("PersonHasEmployee", await ExistingEmployeeAsync(employeeId));
            return new Person(account.Id, account.NameAr, account.NameEn);
        }

        /// <summary>
        /// The job record of the hire, with the grade of the position and the cost center of the department when
        /// none is chosen, the probation end from the branch country when none is given, and the first contract.
        /// </summary>
        private async Task<Hire> HireAsync(CreateEmployeeVM model, HashSet<string> required)
        {
            var context = _uow.DbContext;
            var position = await context.Positions.Where(p => p.Id == model.PositionId)
                .Select(p => new { p.GradeId, p.ApprovedHeadcount, p.SuggestedRoleId }).FirstOrDefaultAsync();
            var country = await context.Locations.Where(l => l.Id == model.LocationId).Select(l => l.Country).FirstOrDefaultAsync();
            var record = new EmployeeJobRecord
            {
                CompanyId = model.CompanyId!.Value,
                LocationId = model.LocationId!.Value,
                DepartmentId = model.DepartmentId!.Value,
                PositionId = model.PositionId!.Value,
                GradeId = model.GradeId ?? position?.GradeId ?? 0,
                CostCenterId = model.CostCenterId
                    ?? await context.Departments.Where(d => d.Id == model.DepartmentId).Select(d => d.CostCenterId).FirstOrDefaultAsync(),
                ManagerEmployeeId = model.ManagerEmployeeId,
                EmploymentTypeId = model.EmploymentTypeId,
                EffectiveFrom = model.HireDate!.Value,
                ChangeType = JobChangeType.Hire,
                NoManagerReason = model.ManagerEmployeeId == null ? model.NoManagerReason?.Trim() : null,
            };
            if (required.Contains(HiringFields.CostCenter) && record.CostCenterId == null)
                throw Invalid("costCenterId", "FieldRequired");

            await _jobRules.CheckAsync(record);
            await RefuseUnavailableLookupAsync(model.EmploymentTypeId, LookupCategoryKeys.EmploymentType, country!, "employmentTypeId", "EmploymentTypeNotAvailable");
            var contract = await ContractAsync(model, country!);
            var probationEnd = await ProbationEndAsync(model, country!);
            if (contract != null && probationEnd != null)
                contract.ProbationDays = probationEnd.Value.DayNumber - contract.StartDate.DayNumber;
            return new Hire(record, position!.ApprovedHeadcount, position.SuggestedRoleId, probationEnd, contract);
        }

        private async Task<DateOnly?> ProbationEndAsync(CreateEmployeeVM model, string country)
        {
            if (model.ProbationEndDate != null || model.StartStatus == nameof(ServiceStatus.Active))
                return model.ProbationEndDate;
            var days = int.Parse(await _settings.GetForCountryAsync(SettingKeys.ProbationDays, country));
            return model.HireDate!.Value.AddDays(days);
        }

        /// <summary>A fixed-term contract ends after the hire date; an indefinite one has no end. It is signed with the hire.</summary>
        private async Task<EmployeeContract?> ContractAsync(CreateEmployeeVM model, string country)
        {
            if (model.ContractTypeId == null)
                return null;
            await RefuseUnavailableLookupAsync(model.ContractTypeId, LookupCategoryKeys.ContractType, country, "contractTypeId", "ContractTypeNotAvailable");

            var typeKey = await _uow.DbContext.Lookups.Where(l => l.Id == model.ContractTypeId).Select(l => l.SystemKey).FirstAsync();
            if (ContractEndRefusal(typeKey, model.ContractEndDate) is string refusal)
                throw Invalid("contractEndDate", refusal);

            return new EmployeeContract
            {
                ContractTypeId = model.ContractTypeId.Value,
                StartDate = model.HireDate!.Value,
                EndDate = model.ContractEndDate,
                NoticeDays = model.NoticeDays,
                WeeklyHours = model.WeeklyHours,
                Status = ContractStatus.Active,
            };
        }

        /// <summary>The message key when the contract type and the end date do not go together: a fixed term needs an end, an indefinite one has none.</summary>
        public static string? ContractEndRefusal(string? contractTypeKey, DateOnly? endDate) => contractTypeKey switch
        {
            LookupKeys.ContractType.FixedTerm when endDate == null => "ContractEndRequired",
            LookupKeys.ContractType.Indefinite when endDate != null => "ContractEndNotAllowed",
            _ => null,
        };

        /// <summary>An active value of the category that applies to every country or to the branch's country.</summary>
        private async Task RefuseUnavailableLookupAsync(int? lookupId, string category, string country, string field, string messageKey)
        {
            if (lookupId is int id && !await _uow.DbContext.IsAvailableAsync(id, category, country))
                throw Invalid(field, messageKey);
        }

        private Task<int> HoldersAsync(int positionId) =>
            _uow.DbContext.EmployeeJobRecords.InForce(HrSettings.Today).CountAsync(j => j.PositionId == positionId);

        /// <summary>
        /// The Employee role, and the position's suggested role when asked: giving a role needs HrUsers.Manage,
        /// and the System Admin role a System Admin, like the users screen.
        /// </summary>
        private async Task<List<string>> AccountRoleIdsAsync(CreateEmployeeVM model, string? suggestedRoleId)
        {
            var roles = _uow.DbContext.Roles;
            var roleIds = new List<string> { await roles.Where(r => r.SystemKey == SystemRoleKeys.Employee).Select(r => r.Id).SingleAsync() };
            if (!model.GrantSuggestedRole)
                return roleIds;
            if (suggestedRoleId == null)
                throw Invalid("grantSuggestedRole", "NoSuggestedRole");
            if (!_currentUser.HasAnyPermission(Permission.HrUsers.Manage)
                || (!_currentUser.IsSystemAdmin && await roles.AnyAsync(r => r.Id == suggestedRoleId && r.SystemKey == SystemRoleKeys.SystemAdmin)))
                throw new ForbiddenException();
            roleIds.Add(suggestedRoleId);
            return [.. roleIds.Distinct()];
        }

        /// <summary>The employee first (its id names the contract's folder), then its job record, status, and contract.</summary>
        private async Task<int> SaveEmployeeAsync(CreateEmployeeVM model, Person person, Hire hire)
        {
            var status = Enum.Parse<ServiceStatus>(model.StartStatus!);
            var employee = new Employee
            {
                Code = await _codes.NextAsync(),
                NameAr = person.NameAr,
                NameEn = person.NameEn,
                PersonalPhone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim(),
                ServiceStatus = status,
                HireDate = model.HireDate!.Value,
                ProbationEndDate = hire.ProbationEndDate,
                CreationRequestId = model.RequestId,
            };
            var context = _uow.DbContext;
            context.Employees.Add(employee);
            await _uow.SaveChangesAsync();

            hire.Record.EmployeeId = employee.Id;
            context.EmployeeJobRecords.Add(hire.Record);
            context.EmployeeStatusHistories.Add(new EmployeeStatusHistory { EmployeeId = employee.Id, Status = status, EffectiveFrom = employee.HireDate });
            if (hire.Contract != null)
            {
                hire.Contract.EmployeeId = employee.Id;
                context.EmployeeContracts.Add(hire.Contract);
            }
            await _uow.SaveChangesAsync();
            return employee.Id;
        }

        /// <summary>
        /// A new account through the users screen's rules, or the linked account with the roles it lacks (its
        /// sessions end, as on the users screen, so the new permissions apply at the next login); then the
        /// account points to the file.
        /// </summary>
        private async Task SaveAccountAsync(CreateEmployeeVM model, Person person, int employeeId, List<string> roleIds)
        {
            var userId = person.UserId;
            if (userId == null)
            {
                userId = await _users.AddUserAsync(new AddUserVM
                {
                    UserName = model.UserName!.Trim(),
                    Email = model.Email!.Trim(),
                    NameAr = person.NameAr,
                    NameEn = person.NameEn,
                    Password = model.Password!,
                    PreferredLanguage = await _settings.GetAsync(SettingKeys.DefaultLanguage),
                    RoleIds = roleIds,
                });
            }
            else
            {
                var context = _uow.DbContext;
                var current = await context.UserRoles.Where(ur => ur.UserId == userId).Select(ur => ur.RoleId).ToListAsync();
                var added = roleIds.Except(current).ToList();
                if (added.Count > 0)
                {
                    context.UserRoles.AddRange(added.Select(roleId => new IdentityUserRole<string> { UserId = userId, RoleId = roleId }));
                    await _uow.SaveChangesAsync();
                    await _sessions.RevokeUserAsync(userId);
                }
            }
            await _users.LinkEmployeeAsync(new LinkEmployeeVM { UserId = userId, EmployeeId = employeeId });
        }

        private async Task RemoveDraftAsync(int? draftId)
        {
            var draft = draftId == null ? null : await _uow.DbContext.EmployeeDrafts.AsTracking().FirstOrDefaultAsync(d => d.Id == draftId);
            if (draft == null)
                return;
            _uow.DbContext.EmployeeDrafts.Remove(draft);
            await _uow.SaveChangesAsync();
        }

        /// <summary>Last, so a refused save before it leaves no file on disk.</summary>
        private async Task SaveContractFileAsync(CreateEmployeeVM model, EmployeeContract? contract, int employeeId)
        {
            if (contract == null || model.ContractFile == null)
                return;
            contract.File = await _files.AddAsync(new FileUpload(model.ContractFile, UploadKind.Document, FileArea.EmployeeContracts, employeeId));
            await _uow.SaveChangesAsync();
        }

        private Task<int?> EmployeeIdOfRequestAsync(Guid requestId) =>
            _uow.DbContext.Employees.Where(e => e.CreationRequestId == requestId).Select(e => (int?)e.Id).FirstOrDefaultAsync();

        private async Task<AccountOptionVM?> AccountByEmailAsync(string email)
        {
            var normalized = _userManager.NormalizeEmail(email.Trim());
            return await ToAccountOptions(_uow.DbContext.Users.Where(u => u.NormalizedEmail == normalized)).FirstOrDefaultAsync();
        }

        private IQueryable<AccountOptionVM> ToAccountOptions(IQueryable<ApplicationUser> users)
        {
            var employees = _uow.DbContext.Employees;
            return users.Select(u => new AccountOptionVM
            {
                Id = u.Id,
                UserName = u.UserName!,
                Email = u.Email!,
                NameAr = u.NameAr,
                NameEn = u.NameEn,
                IsActive = u.IsActive,
                EmployeeId = u.EmployeeId,
                EmployeeCode = employees.Where(e => e.Id == u.EmployeeId).Select(e => e.Code).FirstOrDefault(),
            });
        }

        private async Task<ExistingEmployeeVM> ExistingEmployeeAsync(int employeeId)
        {
            var employee = await _uow.DbContext.Employees.Where(e => e.Id == employeeId)
                .Select(e => new { e.Id, e.Code, e.NameAr, e.NameEn, e.ServiceStatus })
                .SingleAsync();
            return new ExistingEmployeeVM { Id = employee.Id, Code = employee.Code, NameAr = employee.NameAr, NameEn = employee.NameEn, ServiceStatus = employee.ServiceStatus.ToString() };
        }

        /// <summary>The saved employee as the review step shows it: the hire record, the first contract, the account, and the next actions.</summary>
        private async Task<EmployeeCreatedVM> SummaryAsync(int employeeId)
        {
            var context = _uow.DbContext;
            var hire = await context.EmployeeJobRecords.Where(j => j.EmployeeId == employeeId && j.ChangeType == JobChangeType.Hire)
                .Select(j => new
                {
                    Summary = new EmployeeCreatedVM
                    {
                        EmployeeId = j.EmployeeId,
                        Code = j.Employee.Code,
                        NameAr = j.Employee.NameAr,
                        NameEn = j.Employee.NameEn,
                        HireDate = j.Employee.HireDate,
                        ProbationEndDate = j.Employee.ProbationEndDate,
                        Company = new NamedRefVM { Id = j.CompanyId, Code = j.Company.Code, NameAr = j.Company.NameAr, NameEn = j.Company.NameEn },
                        Location = new BranchRefVM { Id = j.LocationId, NameAr = j.Location.NameAr, NameEn = j.Location.NameEn, City = j.Location.City, Country = j.Location.Country },
                        Sector = new NamedRefVM { Id = j.Department.SectorId, Code = j.Department.Sector.Code, NameAr = j.Department.Sector.NameAr, NameEn = j.Department.Sector.NameEn },
                        Department = new NamedRefVM { Id = j.DepartmentId, Code = j.Department.Code, NameAr = j.Department.NameAr, NameEn = j.Department.NameEn },
                        Position = new NamedRefVM { Id = j.PositionId, NameAr = j.Position.NameAr, NameEn = j.Position.NameEn },
                        Grade = new NamedRefVM { Id = j.GradeId, Code = j.Grade.Code, NameAr = j.Grade.NameAr, NameEn = j.Grade.NameEn },
                        Manager = j.Manager == null ? null : new NamedRefVM { Id = j.Manager.Id, Code = j.Manager.Code, NameAr = j.Manager.NameAr, NameEn = j.Manager.NameEn },
                        NoManagerReason = j.NoManagerReason,
                        EmploymentType = j.EmploymentType == null ? null : new NamedRefVM { Id = j.EmploymentType.Id, NameAr = j.EmploymentType.NameAr, NameEn = j.EmploymentType.NameEn },
                        CostCenter = j.CostCenter == null ? null : new NamedRefVM { Id = j.CostCenter.Id, Code = j.CostCenter.Code, NameAr = j.CostCenter.NameAr, NameEn = j.CostCenter.NameEn },
                    },
                    j.Employee.ServiceStatus,
                    j.Position.SuggestedRoleId,
                })
                .SingleAsync();

            var summary = hire.Summary;
            summary.ServiceStatus = hire.ServiceStatus.ToString();
            summary.Contract = await FirstContractAsync(employeeId);
            var account = await context.Users.Where(u => u.EmployeeId == employeeId).Select(u => new { u.Id, u.UserName }).FirstOrDefaultAsync();
            summary.UserId = account?.Id;
            summary.UserName = account?.UserName;
            summary.SuggestedRole = hire.SuggestedRoleId == null ? null : await context.Roles.Where(r => r.Id == hire.SuggestedRoleId)
                .Select(r => new SuggestedRoleVM
                {
                    Id = r.Id,
                    NameAr = r.NameAr,
                    NameEn = r.NameEn,
                    Granted = context.UserRoles.Any(ur => ur.RoleId == r.Id && ur.UserId == summary.UserId),
                })
                .SingleAsync();
            summary.HasOnboardingChecklist = await context.OnboardingChecklists.AnyAsync(c => c.EmployeeId == employeeId);
            summary.NextActions = NextActions(summary);
            return summary;
        }

        private Task<CreatedContractVM?> FirstContractAsync(int employeeId) =>
            _uow.DbContext.EmployeeContracts.Where(c => c.EmployeeId == employeeId)
                .OrderBy(c => c.StartDate)
                .Select(c => new CreatedContractVM
                {
                    Id = c.Id,
                    ContractType = new NamedRefVM { Id = c.ContractTypeId, NameAr = c.ContractType.NameAr, NameEn = c.ContractType.NameEn },
                    StartDate = c.StartDate,
                    EndDate = c.EndDate,
                    NoticeDays = c.NoticeDays,
                    WeeklyHours = c.WeeklyHours,
                    FileName = c.File != null ? c.File.StoredName : null,
                    FileOriginalName = c.File != null ? c.File.OriginalName : null,
                })
                .FirstOrDefaultAsync();

        private static List<string> NextActions(EmployeeCreatedVM summary)
        {
            var actions = new List<string> { "CompleteFile" };
            if (summary.Contract == null)
                actions.Add("AddContract");
            if (summary.HasOnboardingChecklist)
                actions.Add("FollowOnboarding");
            if (summary.SuggestedRole is { Granted: false })
                actions.Add("GrantSuggestedRole");
            return actions;
        }

        private InputValidationException Invalid(string field, string messageKey) =>
            new(new Dictionary<string, string[]> { [field] = [_localizer[messageKey]] });
    }
}
