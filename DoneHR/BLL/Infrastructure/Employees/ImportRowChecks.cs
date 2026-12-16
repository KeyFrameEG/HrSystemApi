using BLL.Infrastructure.Settings;
using BLL.MangmentOpreation;
using DAL.Entities.Employees;
using DAL.Entities.Identity;
using DAL.Seeder;
using Helper;
using Helper.Exceptions;
using Helper.Resources;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace BLL.Infrastructure.Employees
{
    /// <summary>
    /// What the rows checked so far hold, for the checks of the next row: the codes, emails, and user names
    /// already taken in the file (to the row that took them), the status of each row by its code (for a
    /// manager on an earlier row), and the places the file adds to each position.
    /// </summary>
    public sealed class ImportCheckState(IReadOnlySet<string> requiredBySettings, IReadOnlySet<string> explicitUserNames)
    {
        public IReadOnlySet<string> RequiredBySettings { get; } = requiredBySettings;
        public IReadOnlySet<string> ExplicitUserNames { get; } = explicitUserNames;
        public Dictionary<string, int> Codes { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, int> Emails { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, int> UserNames { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, ImportRowStatus> RowStatusByCode { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<int, int> PositionPlaces { get; } = [];
    }

    /// <summary>
    /// The checks of a read row against the database and the rows before it (screen ش02's "Validate"): the
    /// fields Hiring.RequiredFields makes required, duplicates in the file, codes, emails, and user names
    /// already used, the job record rules, the line manager, and the position's headcount. A new account
    /// with no user name takes the email's name, with a number when it is used.
    /// </summary>
    public interface IImportRowChecks : IScopedService
    {
        Task CheckAsync(ImportRowResult row, ImportValues values, int rowNumber, ImportCheckState state);
    }

    public class ImportRowChecks : IImportRowChecks
    {
        private const int UserNameBaseLength = 90;
        private const string DefaultUserName = "user";

        private readonly IUnitOfWork _uow;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IJobRecordRules _jobRules;
        private readonly IHeadcountRule _headcount;
        private readonly IStringLocalizer<SharedResource> _localizer;
        private readonly string _userNameCharacters;

        public ImportRowChecks(
            IUnitOfWork uow,
            UserManager<ApplicationUser> userManager,
            IJobRecordRules jobRules,
            IHeadcountRule headcount,
            IStringLocalizer<SharedResource> localizer,
            IOptions<IdentityOptions> identity)
        {
            _uow = uow;
            _userManager = userManager;
            _jobRules = jobRules;
            _headcount = headcount;
            _localizer = localizer;
            _userNameCharacters = identity.Value.User.AllowedUserNameCharacters;
        }

        public async Task CheckAsync(ImportRowResult row, ImportValues values, int rowNumber, ImportCheckState state)
        {
            CheckRequiredBySettings(row, values, state.RequiredBySettings);
            CheckDuplicate(row, ImportFields.Code, row.Code, state.Codes, rowNumber);
            CheckDuplicate(row, ImportFields.Email, row.Model.Email, state.Emails, rowNumber);
            CheckDuplicate(row, ImportFields.UserName, row.Model.UserName, state.UserNames, rowNumber);
            await CheckCodeAsync(row);
            var linksAccount = await CheckAccountAsync(row);
            if (!linksAccount)
                await ChooseUserNameAsync(row, rowNumber, state);
            await CheckJobAsync(row, state);
            await CheckHeadcountAsync(row, state);

            if (row.Code != null)
                state.RowStatusByCode.TryAdd(row.Code, row.Status);
            if (row.Status is ImportRowStatus.Valid or ImportRowStatus.Warning && row.Model.PositionId is int positionId)
                state.PositionPlaces[positionId] = state.PositionPlaces.GetValueOrDefault(positionId) + 1;
        }

        private void CheckRequiredBySettings(ImportRowResult row, ImportValues values, IReadOnlySet<string> required)
        {
            void Require(string setting, string field, bool missing)
            {
                if (required.Contains(setting) && missing)
                    Refuse(row, field, "FieldRequired");
            }

            Require(HiringFields.Phone, ImportFields.Phone, values[ImportFields.Phone] == null);
            Require(HiringFields.LineManager, ImportFields.NoManagerReason, values[ImportFields.ManagerCode] == null && values[ImportFields.NoManagerReason] == null);
            Require(HiringFields.EmploymentType, ImportFields.EmploymentType, values[ImportFields.EmploymentType] == null);
            Require(HiringFields.CostCenter, ImportFields.CostCenter, values[ImportFields.CostCenter] == null && row.DepartmentCostCenterId == null);
            Require(HiringFields.FirstContract, ImportFields.ContractType, values[ImportFields.ContractType] == null);
        }

        /// <summary>The first row with the value keeps it; a later one is refused with that row's number.</summary>
        private void CheckDuplicate(ImportRowResult row, string field, string? value, Dictionary<string, int> taken, int rowNumber)
        {
            if (value == null)
                return;
            if (taken.TryGetValue(value, out var firstRow))
                row.Errors.Add(ImportRowResult.Issue(field, _localizer["ImportDuplicateInFile", firstRow]));
            else
                taken[value] = rowNumber;
        }

        private async Task CheckCodeAsync(ImportRowResult row)
        {
            if (row.Code == null)
                row.Warnings.Add(ImportRowResult.Issue(ImportFields.Code, _localizer["ImportCodeGenerated"]));
            else if (await _uow.DbContext.Employees.IgnoreQueryFilters().AnyAsync(e => e.Code == row.Code))
                Refuse(row, ImportFields.Code, "ImportCodeTaken");
        }

        /// <summary>
        /// An email of an active account without a file links the employee to it (its names, no new account);
        /// an account with a file or an inactive one is refused, as on the create form. True when it links.
        /// </summary>
        private async Task<bool> CheckAccountAsync(ImportRowResult row)
        {
            if (row.Model.Email == null)
                return false;
            var normalized = _userManager.NormalizeEmail(row.Model.Email);
            var account = await _uow.DbContext.Users.Where(u => u.NormalizedEmail == normalized)
                .Select(u => new { u.IsActive, u.EmployeeId }).FirstOrDefaultAsync();
            if (account == null)
                return false;

            if (account.EmployeeId != null)
                Refuse(row, ImportFields.Email, "PersonHasEmployee");
            else if (!account.IsActive)
                Refuse(row, ImportFields.Email, "AccountNotAvailable");
            else
                row.Warnings.Add(ImportRowResult.Issue(ImportFields.Email, _localizer["ImportLinksAccount"]));
            row.Model.UserName = null;
            return true;
        }

        private async Task ChooseUserNameAsync(ImportRowResult row, int rowNumber, ImportCheckState state)
        {
            if (row.Model.UserName != null)
            {
                if (await UserNameUsedAsync(row.Model.UserName))
                    Refuse(row, ImportFields.UserName, "DuplicateUserName");
                return;
            }
            if (row.Model.Email == null)
                return;

            var localPart = new string([.. row.Model.Email.Split('@')[0].Where(_userNameCharacters.Contains)]);
            var baseName = localPart.Length == 0 ? DefaultUserName : localPart[..Math.Min(localPart.Length, UserNameBaseLength)];
            var candidate = baseName;
            for (var number = 2; state.ExplicitUserNames.Contains(candidate) || state.UserNames.ContainsKey(candidate) || await UserNameUsedAsync(candidate); number++)
                candidate = baseName + number;
            row.Model.UserName = candidate;
            state.UserNames[candidate] = rowNumber;
        }

        private Task<bool> UserNameUsedAsync(string userName)
        {
            var normalized = _userManager.NormalizeName(userName);
            return _uow.DbContext.Users.AnyAsync(u => u.NormalizedUserName == normalized);
        }

        /// <summary>
        /// The job record rules on the row's choices, and the line manager: an employee by code, or a row
        /// before this one (made first at the commit) that is not refused.
        /// </summary>
        private async Task CheckJobAsync(ImportRowResult row, ImportCheckState state)
        {
            var managerId = await ManagerIdAsync(row, state);
            if (!row.HasJob)
                return;

            var model = row.Model;
            var record = new EmployeeJobRecord
            {
                CompanyId = model.CompanyId!.Value,
                LocationId = model.LocationId!.Value,
                DepartmentId = model.DepartmentId!.Value,
                PositionId = model.PositionId!.Value,
                GradeId = model.GradeId ?? row.PositionGradeId ?? 0,
                CostCenterId = model.CostCenterId,
                ManagerEmployeeId = managerId,
                EffectiveFrom = model.HireDate ?? HrSettings.Today,
            };
            try
            {
                await _jobRules.CheckAsync(record);
            }
            catch (InputValidationException refused)
            {
                foreach (var (formField, messages) in refused.Errors)
                    row.Errors.Add(ImportRowResult.Issue(ImportFields.FromFormField(formField), string.Join(" ", messages)));
            }
        }

        private async Task<int?> ManagerIdAsync(ImportRowResult row, ImportCheckState state)
        {
            if (row.ManagerCode == null)
                return null;
            var managerId = await _uow.DbContext.Employees.Where(e => e.Code == row.ManagerCode).Select(e => (int?)e.Id).FirstOrDefaultAsync();
            if (managerId != null)
                return managerId;

            if (!state.RowStatusByCode.TryGetValue(row.ManagerCode, out var managerRow))
                Refuse(row, ImportFields.ManagerCode, "ImportManagerNotFound");
            else if (managerRow is not (ImportRowStatus.Valid or ImportRowStatus.Warning))
                Refuse(row, ImportFields.ManagerCode, "ImportManagerRowNotValid");
            return null;
        }

        /// <summary>Today's holders and the places earlier rows of the file take, under Org.HeadcountOverflow.</summary>
        private async Task CheckHeadcountAsync(ImportRowResult row, ImportCheckState state)
        {
            if (row.Model.PositionId is not int positionId || row.Status is ImportRowStatus.Error or ImportRowStatus.NeedsReview)
                return;
            var context = _uow.DbContext;
            var holders = await context.EmployeeJobRecords.InForce(HrSettings.Today).CountAsync(j => j.PositionId == positionId)
                + state.PositionPlaces.GetValueOrDefault(positionId) + 1;
            var approved = await context.Positions.Where(p => p.Id == positionId).Select(p => p.ApprovedHeadcount).SingleAsync();
            try
            {
                if (await _headcount.CheckAsync(holders, approved))
                    row.Warnings.Add(ImportRowResult.Issue(ImportFields.Position, _localizer["PositionOverHeadcount"]));
            }
            catch (ConflictException refused)
            {
                Refuse(row, ImportFields.Position, refused.MessageKey!);
            }
        }

        private void Refuse(ImportRowResult row, string field, string messageKey) =>
            row.Errors.Add(ImportRowResult.Issue(field, _localizer[messageKey]));
    }
}
