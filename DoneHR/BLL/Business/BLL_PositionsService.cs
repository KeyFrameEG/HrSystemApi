using BLL.Infrastructure.Employees;
using BLL.Infrastructure.Organization;
using BLL.Infrastructure.Persistence;
using BLL.Infrastructure.Settings;
using BLL.MangmentOpreation;
using BLL.Services;
using BLL.ViewModels.Organization;
using DAL.Config.Organization;
using DAL.Entities.Employees;
using DAL.Entities.Organization;
using DAL.Seeder;
using Helper.Exceptions;
using Helper.Resources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace BLL.Business
{
    /// <summary>
    /// Positions and grades. A position is added or moved only under an active department and grade, and
    /// activated only under them, so an active position never sits under an inactive one. A grade's band is
    /// in the system currency, which is locked once a grade exists; a grade an active position uses is not
    /// deactivated. The changes run under the structure lock (OrgStructureLock), like departments.
    /// </summary>
    public class BLL_PositionsService : IPositionsService
    {
        private const string DepartmentIdField = "departmentId";
        private const string GradeIdField = "gradeId";
        private const string SuggestedRoleIdField = "suggestedRoleId";

        private readonly IUnitOfWork _uow;
        private readonly IOrgNames _names;
        private readonly IHrSettings _settings;
        private readonly IHeadcountRule _headcount;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public BLL_PositionsService(IUnitOfWork uow, IOrgNames names, IHrSettings settings, IHeadcountRule headcount, IStringLocalizer<SharedResource> localizer)
        {
            _uow = uow;
            _names = names;
            _settings = settings;
            _headcount = headcount;
            _localizer = localizer;
        }

        private IQueryable<EmployeeJobRecord> JobsInForce() => _uow.DbContext.EmployeeJobRecords.InForce(HrSettings.Today);

        public async Task<List<PositionVM>> GetPositionsAsync(GetPositionsVM model)
        {
            var arabic = OrgNames.IsArabicRequest();
            var jobs = JobsInForce();
            var query = _uow.DbContext.Positions.AsQueryable();
            if (model.CompanyId != null)
                query = query.Where(p => p.Department.Sector.CompanyId == model.CompanyId);
            if (model.DepartmentId != null)
                query = query.Where(p => p.DepartmentId == model.DepartmentId);
            if (model.IsActive != null)
                query = query.Where(p => p.IsActive == model.IsActive);

            var search = OrgNames.TrimToNull(model.Search);
            if (search != null)
                query = query.Where(p => p.NameAr!.Contains(search) || p.NameEn!.Contains(search));

            return await query
                .Select(p => new PositionVM
                {
                    Id = p.Id,
                    Name = (arabic ? p.NameAr ?? p.NameEn : p.NameEn ?? p.NameAr)!,
                    NameAr = p.NameAr,
                    NameEn = p.NameEn,
                    CompanyId = p.Department.Sector.CompanyId,
                    CompanyName = (arabic ? p.Department.Sector.Company.NameAr ?? p.Department.Sector.Company.NameEn
                        : p.Department.Sector.Company.NameEn ?? p.Department.Sector.Company.NameAr)!,
                    DepartmentId = p.DepartmentId,
                    DepartmentCode = p.Department.Code,
                    DepartmentName = (arabic ? p.Department.NameAr ?? p.Department.NameEn : p.Department.NameEn ?? p.Department.NameAr)!,
                    GradeId = p.GradeId,
                    GradeCode = p.Grade.Code,
                    GradeName = (arabic ? p.Grade.NameAr ?? p.Grade.NameEn : p.Grade.NameEn ?? p.Grade.NameAr)!,
                    SuggestedRoleId = p.SuggestedRoleId,
                    SuggestedRoleName = p.SuggestedRole == null ? null : arabic ? p.SuggestedRole.NameAr : p.SuggestedRole.NameEn,
                    ApprovedHeadcount = p.ApprovedHeadcount,
                    CurrentHeadcount = jobs.Count(j => j.PositionId == p.Id),
                    VacantCount = p.ApprovedHeadcount > jobs.Count(j => j.PositionId == p.Id) ? p.ApprovedHeadcount - jobs.Count(j => j.PositionId == p.Id) : 0,
                    IsActive = p.IsActive,
                })
                .OrderBy(p => p.CompanyName)
                .ThenBy(p => p.DepartmentName)
                .ThenBy(p => p.Name)
                .ToListAsync();
        }

        public async Task<int> AddPositionAsync(AddPositionVM model)
        {
            var position = new Position();
            await SavePositionAsync(async () =>
            {
                await ApplyAsync(position, model);
                _uow.DbContext.Positions.Add(position);
            });
            return position.Id;
        }

        /// <summary>
        /// A position with holders stays in its company, and lowering its approved headcount below the holders
        /// follows Org.HeadcountOverflow. True when the save went through over the headcount (Warn).
        /// </summary>
        public async Task<bool> EditPositionAsync(EditPositionVM model)
        {
            var overHeadcount = false;
            await SavePositionAsync(async () =>
            {
                var position = await _uow.DbContext.Positions.AsTracking().Include(p => p.Department.Sector)
                    .FirstOrDefaultAsync(p => p.Id == model.Id)
                    ?? throw new NotFoundException();
                var holders = await JobsInForce().CountAsync(j => j.PositionId == position.Id);
                if (holders > 0 && model.DepartmentId != position.DepartmentId
                    && !await _uow.DbContext.Departments.AnyAsync(d => d.Id == model.DepartmentId && d.Sector.CompanyId == position.Department.Sector.CompanyId))
                    throw new InputValidationException(new Dictionary<string, string[]> { [DepartmentIdField] = [_localizer["PositionHoldersStayInCompany"]] });
                if (model.ApprovedHeadcount < position.ApprovedHeadcount)
                    overHeadcount = await _headcount.CheckAsync(holders, model.ApprovedHeadcount);
                await ApplyAsync(position, model);
            });
            return overHeadcount;
        }

        /// <summary>A position is activated only under an active department and grade.</summary>
        public Task SetPositionActiveAsync(SetPositionActiveVM model) =>
            _uow.InTransactionAsync(async () =>
            {
                await OrgStructureLock.AcquireAsync(_uow);
                var position = await _uow.DbContext.Positions.AsTracking()
                    .Include(p => p.Department).Include(p => p.Grade)
                    .FirstOrDefaultAsync(p => p.Id == model.Id)
                    ?? throw new NotFoundException();
                if (position.IsActive == model.IsActive)
                    return;

                if (model.IsActive && !position.Department.IsActive)
                    throw new ConflictException("PositionDepartmentInactive");
                if (model.IsActive && !position.Grade.IsActive)
                    throw new ConflictException("PositionGradeInactive");
                if (!model.IsActive && await JobsInForce().AnyAsync(j => j.PositionId == position.Id))
                    throw new ConflictException("PositionHasHolders");

                position.IsActive = model.IsActive;
                await _uow.SaveChangesAsync();
            });

        public async Task<List<RoleOptionVM>> GetRoleOptionsAsync()
        {
            var arabic = OrgNames.IsArabicRequest();
            return await _uow.DbContext.Roles
                .OrderByDescending(r => r.IsSystem)
                .ThenBy(r => arabic ? r.NameAr : r.NameEn)
                .Select(r => new RoleOptionVM { Id = r.Id, Name = arabic ? r.NameAr : r.NameEn })
                .ToListAsync();
        }

        public async Task<List<GradeVM>> GetGradesAsync(GetGradesVM model, bool includeBands)
        {
            var arabic = OrgNames.IsArabicRequest();
            var currency = await _settings.GetAsync(SettingKeys.Currency);
            return await _uow.DbContext.Grades
                .Where(g => model.IncludeInactive || g.IsActive)
                .OrderBy(g => g.Code)
                .Select(g => new GradeVM
                {
                    Id = g.Id,
                    Code = g.Code,
                    Name = (arabic ? g.NameAr ?? g.NameEn : g.NameEn ?? g.NameAr)!,
                    NameAr = g.NameAr,
                    NameEn = g.NameEn,
                    MinSalary = includeBands ? g.MinSalary : null,
                    MidSalary = includeBands ? g.MidSalary : null,
                    MaxSalary = includeBands ? g.MaxSalary : null,
                    Currency = currency,
                    IsActive = g.IsActive,
                })
                .ToListAsync();
        }

        /// <summary>Adds (id 0) or edits a grade.</summary>
        public async Task<int> SaveGradeAsync(SaveGradeVM model)
        {
            var grade = new Grade();
            try
            {
                await _uow.InTransactionAsync(async () =>
                {
                    await OrgStructureLock.AcquireAsync(_uow);
                    if (model.Id != 0)
                    {
                        grade = await _uow.DbContext.Grades.AsTracking().FirstOrDefaultAsync(g => g.Id == model.Id)
                            ?? throw new NotFoundException();
                    }

                    await ApplyAsync(grade, model);
                    if (model.Id == 0)
                        _uow.DbContext.Grades.Add(grade);
                    await _uow.SaveChangesAsync();
                });
            }
            catch (DbUpdateException exception) when (exception.IsUniqueViolation())
            {
                throw new ConflictException(exception.IsUniqueViolation(GradeConfig.CodeIndex) ? "GradeCodeExists" : "GradeNameExists");
            }

            return grade.Id;
        }

        private async Task ApplyAsync(Grade grade, SaveGradeVM model)
        {
            var names = await _names.CheckAsync(model.NameAr, model.NameEn);
            var code = model.Code.Trim();
            if (await _uow.DbContext.Grades.AnyAsync(g => g.Id != grade.Id && g.Code == code))
                throw new ConflictException("GradeCodeExists");

            var nameTaken = await _uow.DbContext.Grades.AnyAsync(g => g.Id != grade.Id
                && ((names.NameAr != null && g.NameAr == names.NameAr) || (names.NameEn != null && g.NameEn == names.NameEn)));
            if (nameTaken)
                throw new ConflictException("GradeNameExists");

            if (grade.Id == 0 && await CurrencyChangeScheduledAsync())
                throw new ConflictException("GradeCurrencyChangeScheduled");
            if (grade.Id != 0 && grade.IsActive && !model.IsActive
                && await _uow.DbContext.Positions.AnyAsync(p => p.GradeId == grade.Id && p.IsActive))
                throw new ConflictException("GradeInUse");

            grade.Code = code;
            grade.NameAr = names.NameAr;
            grade.NameEn = names.NameEn;
            grade.MinSalary = model.MinSalary;
            grade.MidSalary = model.MidSalary;
            grade.MaxSalary = model.MaxSalary;
            grade.IsActive = model.IsActive;
        }

        /// <summary>
        /// The currency is locked once a grade exists (BLL_SettingsService); a change already scheduled for
        /// a later day would still change the bands' meaning, so the first grades wait until it takes effect.
        /// A scheduled day whose last saved value is today's currency (a change taken back) changes nothing.
        /// </summary>
        private async Task<bool> CurrencyChangeScheduledAsync()
        {
            var today = HrSettings.Today;
            var current = await _settings.GetAsync(SettingKeys.Currency);
            var scheduled = await _uow.DbContext.HrSettings
                .Where(s => s.Key == SettingKeys.Currency && s.EffectiveFrom > today)
                .Select(s => new { s.Id, s.EffectiveFrom, s.Value })
                .ToListAsync();
            return scheduled.GroupBy(s => s.EffectiveFrom).Any(day => day.MaxBy(s => s.Id)!.Value != current);
        }

        /// <summary>
        /// A title taken by another request between the check and the save is refused by the unique
        /// indexes; the structure lock keeps the department and grade states true until the save.
        /// </summary>
        private async Task SavePositionAsync(Func<Task> change)
        {
            try
            {
                await _uow.InTransactionAsync(async () =>
                {
                    await OrgStructureLock.AcquireAsync(_uow);
                    await change();
                    await _uow.SaveChangesAsync();
                });
            }
            catch (DbUpdateException exception) when (exception.IsUniqueViolation())
            {
                throw new ConflictException("PositionNameExists");
            }
        }

        private async Task ApplyAsync(Position position, AddPositionVM model)
        {
            var names = await _names.CheckAsync(model.NameAr, model.NameEn);
            var suggestedRoleId = OrgNames.TrimToNull(model.SuggestedRoleId);
            await CheckReferencesAsync(position, model, suggestedRoleId);

            var nameTaken = await _uow.DbContext.Positions.AnyAsync(p => p.Id != position.Id && p.DepartmentId == model.DepartmentId
                && ((names.NameAr != null && p.NameAr == names.NameAr) || (names.NameEn != null && p.NameEn == names.NameEn)));
            if (nameTaken)
                throw new ConflictException("PositionNameExists");

            position.NameAr = names.NameAr;
            position.NameEn = names.NameEn;
            position.DepartmentId = model.DepartmentId;
            position.GradeId = model.GradeId;
            position.SuggestedRoleId = suggestedRoleId;
            position.ApprovedHeadcount = model.ApprovedHeadcount;
        }

        /// <summary>
        /// 400 on the field of each wrong department, grade, or role, all at once. A newly chosen department
        /// or grade must exist and be active; a kept one may be inactive while the position is inactive too.
        /// </summary>
        private async Task CheckReferencesAsync(Position position, AddPositionVM model, string? suggestedRoleId)
        {
            var isNew = position.Id == 0;
            var errors = new Dictionary<string, string[]>();
            if ((isNew || model.DepartmentId != position.DepartmentId)
                && !await _uow.DbContext.Departments.AnyAsync(d => d.Id == model.DepartmentId && d.IsActive))
                errors[DepartmentIdField] = [_localizer["DepartmentNotAvailable"]];
            if ((isNew || model.GradeId != position.GradeId)
                && !await _uow.DbContext.Grades.AnyAsync(g => g.Id == model.GradeId && g.IsActive))
                errors[GradeIdField] = [_localizer["GradeNotAvailable"]];
            if (suggestedRoleId != null && !await _uow.DbContext.Roles.AnyAsync(r => r.Id == suggestedRoleId))
                errors[SuggestedRoleIdField] = [_localizer["SuggestedRoleNotAvailable"]];
            if (errors.Count > 0)
                throw new InputValidationException(errors);
        }
    }
}
