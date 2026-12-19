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
using Helper.Exceptions;
using Helper.Resources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace BLL.Business
{
    /// <summary>
    /// Departments and cost centers. A department sits in its sector's tree: its parent is in the same
    /// sector, the tree never loops, and moving a department to another sector of its company moves its
    /// sub-departments with it. A department's cost center is of its company. An active department has an
    /// active sector, parent, and cost center, so these are chosen only when active, and a department is
    /// activated only under active ones. Nothing is deleted: a department in use or a cost center used by
    /// an active department is not deactivated. The changes run under the structure lock (OrgStructureLock).
    /// </summary>
    public class BLL_DepartmentsService : IDepartmentsService
    {
        private const string CompanyIdField = "companyId";
        private const string SectorIdField = "sectorId";
        private const string ParentIdField = "parentId";
        private const string CostCenterIdField = "costCenterId";
        private const string HeadEmployeeIdField = "headEmployeeId";

        private readonly IUnitOfWork _uow;
        private readonly IOrgNames _names;
        private readonly IOrgImpact _impact;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public BLL_DepartmentsService(IUnitOfWork uow, IOrgNames names, IOrgImpact impact, IStringLocalizer<SharedResource> localizer)
        {
            _uow = uow;
            _names = names;
            _impact = impact;
            _localizer = localizer;
        }

        public async Task<List<DepartmentVM>> GetDepartmentsAsync(GetDepartmentsVM model)
        {
            var arabic = OrgNames.IsArabicRequest();
            var jobs = _uow.DbContext.EmployeeJobRecords.InForce(HrSettings.Today);
            var query = _uow.DbContext.Departments.AsQueryable();
            if (model.CompanyId != null)
                query = query.Where(d => d.Sector.CompanyId == model.CompanyId);
            if (model.SectorId != null)
                query = query.Where(d => d.SectorId == model.SectorId);
            if (model.IsActive != null)
                query = query.Where(d => d.IsActive == model.IsActive);

            var search = OrgNames.TrimToNull(model.Search);
            if (search != null)
                query = query.Where(d => d.Code.Contains(search) || d.NameAr!.Contains(search) || d.NameEn!.Contains(search));

            return await query
                .Select(d => new DepartmentVM
                {
                    Id = d.Id,
                    Code = d.Code,
                    Name = (arabic ? d.NameAr ?? d.NameEn : d.NameEn ?? d.NameAr)!,
                    NameAr = d.NameAr,
                    NameEn = d.NameEn,
                    CompanyId = d.Sector.CompanyId,
                    CompanyName = (arabic ? d.Sector.Company.NameAr ?? d.Sector.Company.NameEn : d.Sector.Company.NameEn ?? d.Sector.Company.NameAr)!,
                    SectorId = d.SectorId,
                    SectorName = (arabic ? d.Sector.NameAr ?? d.Sector.NameEn : d.Sector.NameEn ?? d.Sector.NameAr)!,
                    ParentId = d.ParentDepartmentId,
                    ParentName = d.ParentDepartment == null ? null
                        : arabic ? d.ParentDepartment.NameAr ?? d.ParentDepartment.NameEn : d.ParentDepartment.NameEn ?? d.ParentDepartment.NameAr,
                    CostCenterId = d.CostCenterId,
                    CostCenterCode = d.CostCenter == null ? null : d.CostCenter.Code,
                    CostCenterName = d.CostCenter == null ? null
                        : arabic ? d.CostCenter.NameAr ?? d.CostCenter.NameEn : d.CostCenter.NameEn ?? d.CostCenter.NameAr,
                    HeadEmployeeId = d.HeadEmployeeId,
                    HeadName = d.HeadEmployee == null ? null : arabic ? d.HeadEmployee.NameAr : d.HeadEmployee.NameEn,
                    EmployeeCount = jobs.Count(j => j.DepartmentId == d.Id),
                    IsActive = d.IsActive,
                })
                .OrderBy(d => d.CompanyName)
                .ThenBy(d => d.SectorName)
                .ThenBy(d => d.Name)
                .ToListAsync();
        }

        public async Task<List<SectorTreeVM>> GetDepartmentTreeAsync(GetDepartmentTreeVM model)
        {
            var arabic = OrgNames.IsArabicRequest();
            var jobs = _uow.DbContext.EmployeeJobRecords.InForce(HrSettings.Today);
            var sectors = await _uow.DbContext.Sectors
                .Where(s => model.IncludeInactive || s.IsActive)
                .Where(s => model.CompanyId == null || s.CompanyId == model.CompanyId)
                .Select(s => new SectorTreeVM
                {
                    Id = s.Id,
                    CompanyId = s.CompanyId,
                    CompanyName = (arabic ? s.Company.NameAr ?? s.Company.NameEn : s.Company.NameEn ?? s.Company.NameAr)!,
                    Code = s.Code,
                    Name = (arabic ? s.NameAr ?? s.NameEn : s.NameEn ?? s.NameAr)!,
                    HeadName = s.HeadEmployee == null ? null : arabic ? s.HeadEmployee.NameAr : s.HeadEmployee.NameEn,
                    IsActive = s.IsActive,
                })
                .OrderBy(s => s.CompanyName)
                .ThenBy(s => s.Name)
                .ToListAsync();

            var departments = await _uow.DbContext.Departments
                .Where(d => model.IncludeInactive || d.IsActive)
                .Where(d => model.CompanyId == null || d.Sector.CompanyId == model.CompanyId)
                .Select(d => new SectorDepartment(d.SectorId, new DepartmentNodeVM
                {
                    Id = d.Id,
                    Code = d.Code,
                    Name = (arabic ? d.NameAr ?? d.NameEn : d.NameEn ?? d.NameAr)!,
                    ParentId = d.ParentDepartmentId,
                    HeadName = d.HeadEmployee == null ? null : arabic ? d.HeadEmployee.NameAr : d.HeadEmployee.NameEn,
                    EmployeeCount = jobs.Count(j => j.DepartmentId == d.Id),
                    IsActive = d.IsActive,
                }))
                .ToListAsync();

            var vacancies = await VacanciesByDepartmentAsync(jobs);
            foreach (var (_, node) in departments)
                node.VacantCount = vacancies.GetValueOrDefault(node.Id);

            PlaceInTreeOrder(sectors, departments);
            return sectors;
        }

        /// <summary>
        /// Open places per department: each active position's approved headcount minus its holders, never
        /// below zero, summed in memory (SQL Server cannot sum over the holders subquery).
        /// </summary>
        private async Task<Dictionary<int, int>> VacanciesByDepartmentAsync(IQueryable<EmployeeJobRecord> jobs)
        {
            var positions = await _uow.DbContext.Positions.Where(p => p.IsActive)
                .Select(p => new { p.DepartmentId, Open = p.ApprovedHeadcount - jobs.Count(j => j.PositionId == p.Id) })
                .ToListAsync();
            return positions.GroupBy(p => p.DepartmentId).ToDictionary(g => g.Key, g => g.Sum(p => Math.Max(0, p.Open)));
        }

        public async Task<int> AddDepartmentAsync(AddDepartmentVM model)
        {
            var department = new Department();
            await SaveDepartmentAsync(async () =>
            {
                await ApplyAsync(department, model);
                _uow.DbContext.Departments.Add(department);
            });
            return department.Id;
        }

        public Task EditDepartmentAsync(EditDepartmentVM model) =>
            SaveDepartmentAsync(async () =>
            {
                var department = await _uow.DbContext.Departments.AsTracking().FirstOrDefaultAsync(d => d.Id == model.Id)
                    ?? throw new NotFoundException();
                await ApplyAsync(department, model);
            });

        /// <summary>A department in use is not deactivated: 409 with its impact, so the screen shows what to move first.</summary>
        public Task SetDepartmentActiveAsync(SetDepartmentActiveVM model) =>
            _uow.InTransactionAsync(async () =>
            {
                await OrgStructureLock.AcquireAsync(_uow);
                var department = await _uow.DbContext.Departments.AsTracking()
                    .Include(d => d.Sector).Include(d => d.ParentDepartment).Include(d => d.CostCenter)
                    .FirstOrDefaultAsync(d => d.Id == model.Id)
                    ?? throw new NotFoundException();
                if (department.IsActive == model.IsActive)
                    return;

                if (model.IsActive)
                {
                    if (!department.Sector.IsActive || department.ParentDepartment is { IsActive: false })
                        throw new ConflictException("DepartmentActivateParentsFirst");
                    if (department.CostCenter is { IsActive: false })
                        throw new ConflictException("DepartmentCostCenterInactive");
                }
                else
                {
                    var impact = await _impact.DepartmentAsync(department.Id);
                    if (!impact.CanDeactivate)
                        throw new ConflictException("DepartmentInUse", impact);
                }

                department.IsActive = model.IsActive;
                await _uow.SaveChangesAsync();
            });

        public Task<DepartmentImpactVM> GetDepartmentImpactAsync(GetImpactVM model) => _impact.DepartmentAsync(model.Id);

        public async Task<List<CostCenterVM>> GetCostCentersAsync(GetCostCentersVM model)
        {
            var arabic = OrgNames.IsArabicRequest();
            return await _uow.DbContext.CostCenters
                .Where(c => model.IncludeInactive || c.IsActive)
                .Where(c => model.CompanyId == null || c.CompanyId == model.CompanyId)
                .Select(c => new CostCenterVM
                {
                    Id = c.Id,
                    CompanyId = c.CompanyId,
                    CompanyName = (arabic ? c.Company.NameAr ?? c.Company.NameEn : c.Company.NameEn ?? c.Company.NameAr)!,
                    Code = c.Code,
                    Name = (arabic ? c.NameAr ?? c.NameEn : c.NameEn ?? c.NameAr)!,
                    NameAr = c.NameAr,
                    NameEn = c.NameEn,
                    IsActive = c.IsActive,
                    DepartmentCount = _uow.DbContext.Departments.Count(d => d.CostCenterId == c.Id && d.IsActive),
                })
                .OrderBy(c => c.CompanyName)
                .ThenBy(c => c.Name)
                .ToListAsync();
        }

        /// <summary>Adds (id 0) or edits a cost center.</summary>
        public async Task<int> SaveCostCenterAsync(SaveCostCenterVM model)
        {
            var costCenter = new CostCenter();
            try
            {
                await _uow.InTransactionAsync(async () =>
                {
                    await OrgStructureLock.AcquireAsync(_uow);
                    if (model.Id != 0)
                    {
                        costCenter = await _uow.DbContext.CostCenters.AsTracking().FirstOrDefaultAsync(c => c.Id == model.Id)
                            ?? throw new NotFoundException();
                    }

                    await ApplyAsync(costCenter, model);
                    if (model.Id == 0)
                        _uow.DbContext.CostCenters.Add(costCenter);
                    await _uow.SaveChangesAsync();
                });
            }
            catch (DbUpdateException exception) when (exception.IsUniqueViolation())
            {
                throw new ConflictException(exception.IsUniqueViolation(CostCenterConfig.CodeIndex) ? "CostCenterCodeExists" : "CostCenterNameExists");
            }

            return costCenter.Id;
        }

        private async Task ApplyAsync(CostCenter costCenter, SaveCostCenterVM model)
        {
            var names = await _names.CheckAsync(model.NameAr, model.NameEn);
            await CheckCostCenterCompanyAsync(costCenter, model.CompanyId);

            var code = model.Code.Trim();
            if (await _uow.DbContext.CostCenters.AnyAsync(c => c.Id != costCenter.Id && c.Code == code))
                throw new ConflictException("CostCenterCodeExists");

            var nameTaken = await _uow.DbContext.CostCenters.AnyAsync(c => c.Id != costCenter.Id && c.CompanyId == model.CompanyId
                && ((names.NameAr != null && c.NameAr == names.NameAr) || (names.NameEn != null && c.NameEn == names.NameEn)));
            if (nameTaken)
                throw new ConflictException("CostCenterNameExists");

            await CheckCostCenterStateChangeAsync(costCenter, model);

            costCenter.CompanyId = model.CompanyId;
            costCenter.NameAr = names.NameAr;
            costCenter.NameEn = names.NameEn;
            costCenter.Code = code;
            costCenter.IsActive = model.IsActive;
        }

        /// <summary>
        /// A newly chosen company must be active. A cost center that departments use stays in its company,
        /// because a department's cost center is of the department's company.
        /// </summary>
        private async Task CheckCostCenterCompanyAsync(CostCenter costCenter, int companyId)
        {
            var isNew = costCenter.Id == 0;
            if (!isNew && costCenter.CompanyId == companyId)
                return;

            if (!await _uow.DbContext.Companies.AnyAsync(c => c.Id == companyId && c.IsActive))
                throw FieldError(CompanyIdField, "CompanyNotAvailable");
            if (!isNew && await _uow.DbContext.Departments.AnyAsync(d => d.CostCenterId == costCenter.Id))
                throw FieldError(CompanyIdField, "CostCenterCompanyLocked");
        }

        /// <summary>A cost center is activated only under an active company, and not deactivated while an active department uses it.</summary>
        private async Task CheckCostCenterStateChangeAsync(CostCenter costCenter, SaveCostCenterVM model)
        {
            if (costCenter.Id == 0 || costCenter.IsActive == model.IsActive)
                return;

            if (model.IsActive)
            {
                if (!await _uow.DbContext.Companies.AnyAsync(c => c.Id == model.CompanyId && c.IsActive))
                    throw new ConflictException("CostCenterCompanyInactive");
            }
            else if (await _uow.DbContext.Departments.AnyAsync(d => d.CostCenterId == costCenter.Id && d.IsActive))
            {
                throw new ConflictException("CostCenterInUse");
            }
        }

        /// <summary>
        /// Each department goes right after its parent, siblings by name. A department whose parent is
        /// not in the list (left out as inactive) is shown at the top of its sector rather than lost.
        /// </summary>
        private static void PlaceInTreeOrder(List<SectorTreeVM> sectors, List<SectorDepartment> departments)
        {
            var loaded = departments.Select(d => d.Node.Id).ToHashSet();
            bool IsRoot(DepartmentNodeVM node) => node.ParentId is not int parentId || !loaded.Contains(parentId);

            var children = departments
                .Where(d => !IsRoot(d.Node))
                .GroupBy(d => d.Node.ParentId!.Value)
                .ToDictionary(g => g.Key, g => g.Select(d => d.Node).OrderBy(n => n.Name, StringComparer.CurrentCulture).ToList());

            foreach (var sector in sectors)
            {
                var roots = departments
                    .Where(d => d.SectorId == sector.Id && IsRoot(d.Node))
                    .Select(d => d.Node)
                    .OrderBy(n => n.Name, StringComparer.CurrentCulture);
                foreach (var root in roots)
                    AddInTreeOrder(sector.Departments, root, 0, children);
            }
        }

        private static void AddInTreeOrder(List<DepartmentNodeVM> ordered, DepartmentNodeVM node, int level,
            Dictionary<int, List<DepartmentNodeVM>> children)
        {
            node.Level = level;
            var own = children.GetValueOrDefault(node.Id) ?? [];
            node.ChildCount = own.Count;
            ordered.Add(node);
            foreach (var child in own)
                AddInTreeOrder(ordered, child, level + 1, children);
        }

        /// <summary>
        /// A code or name taken by another request between the check and the save is refused by the
        /// unique indexes; the structure lock keeps the tree rules true between the checks and the save.
        /// </summary>
        private async Task SaveDepartmentAsync(Func<Task> change)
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
                throw new ConflictException(exception.IsUniqueViolation(DepartmentConfig.CodeIndex) ? "DepartmentCodeExists" : "DepartmentNameExists");
            }
        }

        private async Task ApplyAsync(Department department, AddDepartmentVM model)
        {
            var names = await _names.CheckAsync(model.NameAr, model.NameEn);
            var code = model.Code.Trim();
            await CheckReferencesAsync(department, model);
            await RefuseTakenCodeOrNameAsync(department, model, code, names);

            if (department.Id != 0 && model.SectorId != department.SectorId)
                await MoveSubDepartmentsAsync(department.Id, model.SectorId);

            department.NameAr = names.NameAr;
            department.NameEn = names.NameEn;
            department.Code = code;
            department.SectorId = model.SectorId;
            department.ParentDepartmentId = model.ParentId;
            department.CostCenterId = model.CostCenterId;
            department.HeadEmployeeId = model.HeadEmployeeId;
        }

        /// <summary>400 on the field of each wrong sector, parent, or cost center, all at once.</summary>
        private async Task CheckReferencesAsync(Department department, AddDepartmentVM model)
        {
            var sector = await _uow.DbContext.Sectors.Where(s => s.Id == model.SectorId)
                .Select(s => new ChosenRecord(s.CompanyId, s.IsActive)).FirstOrDefaultAsync();

            var errors = new Dictionary<string, string[]>();
            AddError(errors, SectorIdField, await SectorErrorAsync(department, model, sector));
            AddError(errors, ParentIdField, await ParentErrorAsync(department, model));
            AddError(errors, CostCenterIdField, await CostCenterErrorAsync(department, model, sector));
            AddError(errors, HeadEmployeeIdField, await HeadErrorAsync(department, model, sector));
            if (errors.Count > 0)
                throw new InputValidationException(errors);
        }

        /// <summary>A newly chosen sector must exist, be active, and, when the department moves, be of its company.</summary>
        private async Task<string?> SectorErrorAsync(Department department, AddDepartmentVM model, ChosenRecord? sector)
        {
            var isNew = department.Id == 0;
            if (!isNew && model.SectorId == department.SectorId)
                return null;
            if (sector is not { IsActive: true })
                return "SectorNotAvailable";

            if (!isNew)
            {
                var currentCompanyId = await _uow.DbContext.Sectors.Where(s => s.Id == department.SectorId).Select(s => s.CompanyId).FirstAsync();
                if (sector.CompanyId != currentCompanyId)
                    return "DepartmentOtherCompany";
            }

            return null;
        }

        /// <summary>The parent must exist, be active when newly chosen, not be the department or one of its sub-departments, and be in the same sector.</summary>
        private async Task<string?> ParentErrorAsync(Department department, AddDepartmentVM model)
        {
            if (model.ParentId is not int parentId)
                return null;

            var isNew = department.Id == 0;
            var parent = await _uow.DbContext.Departments.Where(d => d.Id == parentId)
                .Select(d => new { d.SectorId, d.IsActive }).FirstOrDefaultAsync();
            var parentChanged = isNew || parentId != department.ParentDepartmentId;
            if (parent == null || (parentChanged && !parent.IsActive))
                return "ParentDepartmentNotAvailable";
            if (!isNew && LeadsBackTo(await LoadParentsAsync(), parentId, department.Id))
                return "DepartmentParentCycle";
            if (parent.SectorId != model.SectorId)
                return "ParentDepartmentOtherSector";
            return null;
        }

        /// <summary>The cost center must exist, be active when newly chosen, and be of the sector's company.</summary>
        private async Task<string?> CostCenterErrorAsync(Department department, AddDepartmentVM model, ChosenRecord? sector)
        {
            if (model.CostCenterId is not int costCenterId)
                return null;

            var costCenter = await _uow.DbContext.CostCenters.Where(c => c.Id == costCenterId)
                .Select(c => new ChosenRecord(c.CompanyId, c.IsActive)).FirstOrDefaultAsync();
            var costCenterChanged = department.Id == 0 || costCenterId != department.CostCenterId;
            if (costCenter == null || (costCenterChanged && !costCenter.IsActive))
                return "CostCenterNotAvailable";
            if (sector != null && costCenter.CompanyId != sector.CompanyId)
                return "CostCenterOtherCompany";
            return null;
        }

        /// <summary>A newly chosen head must be an employee in service of the sector's company.</summary>
        private async Task<string?> HeadErrorAsync(Department department, AddDepartmentVM model, ChosenRecord? sector)
        {
            if (model.HeadEmployeeId is not int headId || sector == null)
                return null;
            if (department.Id != 0 && headId == department.HeadEmployeeId)
                return null;
            return await _uow.DbContext.CanHeadAsync(headId, sector.CompanyId) ? null : "HeadNotAvailable";
        }

        private void AddError(Dictionary<string, string[]> errors, string field, string? messageKey)
        {
            if (messageKey != null)
                errors[field] = [_localizer[messageKey]];
        }

        private InputValidationException FieldError(string field, string messageKey) =>
            new(new Dictionary<string, string[]> { [field] = [_localizer[messageKey]] });

        /// <summary>The code among all departments; each name among the departments with the same sector and parent.</summary>
        private async Task RefuseTakenCodeOrNameAsync(Department department, AddDepartmentVM model, string code, BilingualName names)
        {
            if (await _uow.DbContext.Departments.AnyAsync(d => d.Id != department.Id && d.Code == code))
                throw new ConflictException("DepartmentCodeExists");

            var nameTaken = await _uow.DbContext.Departments.AnyAsync(d => d.Id != department.Id
                && d.SectorId == model.SectorId && d.ParentDepartmentId == model.ParentId
                && ((names.NameAr != null && d.NameAr == names.NameAr) || (names.NameEn != null && d.NameEn == names.NameEn)));
            if (nameTaken)
                throw new ConflictException("DepartmentNameExists");
        }

        /// <summary>Every department's parent, to walk the tree in memory.</summary>
        private Task<Dictionary<int, int?>> LoadParentsAsync() =>
            _uow.DbContext.Departments.ToDictionaryAsync(d => d.Id, d => d.ParentDepartmentId);

        /// <summary>True when the department itself is the new parent or one of the new parent's ancestors.</summary>
        private static bool LeadsBackTo(Dictionary<int, int?> parents, int newParentId, int departmentId)
        {
            var visited = new HashSet<int>();
            for (int? current = newParentId; current is int id && visited.Add(id); current = parents.GetValueOrDefault(id))
            {
                if (id == departmentId)
                    return true;
            }

            return false;
        }

        /// <summary>A sub-department is always in its parent's sector, so the whole branch moves together.</summary>
        private async Task MoveSubDepartmentsAsync(int departmentId, int sectorId)
        {
            var parents = await LoadParentsAsync();
            var branch = new HashSet<int>();
            var pending = new Queue<int>([departmentId]);
            while (pending.TryDequeue(out var id))
            {
                foreach (var child in parents.Where(p => p.Value == id).Select(p => p.Key))
                {
                    if (branch.Add(child))
                        pending.Enqueue(child);
                }
            }

            if (branch.Count == 0)
                return;

            var subDepartments = await _uow.DbContext.Departments.AsTracking().Where(d => branch.Contains(d.Id)).ToListAsync();
            foreach (var subDepartment in subDepartments)
                subDepartment.SectorId = sectorId;
        }

        private sealed record SectorDepartment(int SectorId, DepartmentNodeVM Node);

        /// <summary>The company and state of a chosen sector or cost center.</summary>
        private sealed record ChosenRecord(int CompanyId, bool IsActive);
    }
}
