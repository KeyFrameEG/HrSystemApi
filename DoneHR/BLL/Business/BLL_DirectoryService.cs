using System.Linq.Expressions;
using BLL.Infrastructure.Employees;
using BLL.Infrastructure.Organization;
using BLL.Infrastructure.Settings;
using BLL.MangmentOpreation;
using BLL.Services;
using BLL.ViewModels.Employees;
using BLL.ViewModels.Organization;
using DAL.Entities.Employees;
using DAL.Seeder;
using Helper;
using Helper.Auth;
using Helper.Exceptions;
using Helper.Resources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace BLL.Business
{
    /// <summary>
    /// Finding employees: the directory (ش02), the org chart (ش12), and the typed picker of every field that
    /// chooses an employee. Every read starts from the user's scope (plan section 4.3); the org chart's
    /// structure is shown to everyone, its employees only within scope.
    /// </summary>
    public class BLL_DirectoryService : IDirectoryService
    {
        private const int PickerSize = 20;

        private static readonly ServiceStatus[] EndedStatuses = [ServiceStatus.Resigned, ServiceStatus.Terminated];

        private static readonly Dictionary<string, Expression<Func<EmployeeJobRecord, object>>> SortKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            ["code"] = j => j.Employee.Code,
            ["nameAr"] = j => j.Employee.NameAr,
            ["nameEn"] = j => j.Employee.NameEn,
            ["hireDate"] = j => j.Employee.HireDate,
            ["serviceStatus"] = j => j.Employee.ServiceStatus,
        };

        private readonly IUnitOfWork _uow;
        private readonly IEmployeeScope _scope;
        private readonly IDepartmentsService _departments;
        private readonly IHrSettings _settings;
        private readonly ICurrentUser _currentUser;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public BLL_DirectoryService(
            IUnitOfWork uow,
            IEmployeeScope scope,
            IDepartmentsService departments,
            IHrSettings settings,
            ICurrentUser currentUser,
            IStringLocalizer<SharedResource> localizer)
        {
            _uow = uow;
            _scope = scope;
            _departments = departments;
            _settings = settings;
            _currentUser = currentUser;
            _localizer = localizer;
        }

        /// <summary>
        /// HR opens the directory by permission; a line manager or a head opens it by relationship and sees
        /// their people. Anyone else gets 403.
        /// </summary>
        public async Task<(List<EmployeeListItemVM> Employees, int TotalCount)> GetEmployeesAsync(GetEmployeesVM model)
        {
            if (!IsHr() && !await _scope.SeesOthersAsync())
                throw new ForbiddenException();

            var records = Filter(Visible(_uow.DbContext.EmployeeJobRecords.Current(_uow.DbContext, HrSettings.Today)), model);
            var totalCount = await records.CountAsync();
            var employees = await ToListItems(Sort(records, model))
                .Skip((model.PageNumber - 1) * model.PageSize)
                .Take(model.PageSize)
                .ToListAsync();
            return (employees, totalCount);
        }

        public async Task<OrgChartVM> GetOrgChartAsync(GetOrgChartVM model)
        {
            var arabic = OrgNames.IsArabicRequest();
            var companies = await ChartCompaniesAsync(model, arabic);
            var companyIds = companies.Select(c => c.Id).ToList();
            var sectors = (await _departments.GetDepartmentTreeAsync(new GetDepartmentTreeVM { CompanyId = model.CompanyId, IncludeInactive = model.IncludeInactive }))
                .Where(s => (model.SectorId == null || s.Id == model.SectorId) && companyIds.Contains(s.CompanyId))
                .ToList();
            var departmentIds = sectors.SelectMany(s => s.Departments).Select(d => d.Id).ToList();
            var people = await ChartEmployeesAsync(departmentIds, model.Search, arabic);
            var vacancies = await ChartVacanciesAsync(departmentIds, arabic);

            foreach (var company in companies)
                company.Sectors = [.. sectors.Where(s => s.CompanyId == company.Id).Select(s => ToChartSector(s, people, vacancies))];

            return new OrgChartVM
            {
                Currency = await _settings.GetAsync(SettingKeys.Currency),
                Companies = companies,
                List = [.. ListRows(companies)],
            };
        }

        /// <summary>The companies of the chart, each with its active branches.</summary>
        private async Task<List<OrgChartCompanyVM>> ChartCompaniesAsync(GetOrgChartVM model, bool arabic)
        {
            var context = _uow.DbContext;
            var companies = await context.Companies
                .Where(c => model.IncludeInactive || c.IsActive)
                .Where(c => model.CompanyId == null || c.Id == model.CompanyId)
                .OrderBy(c => c.Code)
                .Select(c => new OrgChartCompanyVM
                {
                    Id = c.Id,
                    Code = c.Code,
                    Name = (arabic ? c.NameAr ?? c.NameEn : c.NameEn ?? c.NameAr)!,
                })
                .ToListAsync();
            var companyIds = companies.Select(c => c.Id).ToList();
            var branches = await context.Locations.Where(l => l.IsActive && companyIds.Contains(l.CompanyId))
                .Select(l => new { l.CompanyId, Branch = new OrgChartBranchVM { Id = l.Id, Name = (arabic ? l.NameAr ?? l.NameEn : l.NameEn ?? l.NameAr)!, City = l.City, Country = l.Country } })
                .ToListAsync();
            foreach (var company in companies)
                company.Branches = [.. branches.Where(b => b.CompanyId == company.Id).Select(b => b.Branch).OrderBy(b => b.Name, StringComparer.CurrentCulture)];
            return companies;
        }

        /// <summary>
        /// A short page of employees for a field that chooses one. Work purposes give employees in service
        /// (BR-05), record purposes give every status, and rehire only those whose service ended.
        /// </summary>
        public async Task<List<EmployeePickerItemVM>> GetEmployeePickerAsync(GetEmployeePickerVM model)
        {
            var purpose = EmployeePickerPurposes.Find(model.Purpose)!;
            if (purpose.Permissions.Length > 0 && !_currentUser.IsSystemAdmin && !_currentUser.HasAnyPermission(purpose.Permissions))
                throw new ForbiddenException();

            var records = await PickerVisibleAsync(PickerRecords(purpose.Kind), purpose);
            records = await NarrowPickerAsync(records.MatchingSearch(model.Search), purpose, model);
            return await records
                .OrderBy(j => j.Employee.NameAr)
                .ThenBy(j => j.Employee.Code)
                .Take(PickerSize)
                .Select(j => new EmployeePickerItemVM
                {
                    Id = j.EmployeeId,
                    Code = j.Employee.Code,
                    NameAr = j.Employee.NameAr,
                    NameEn = j.Employee.NameEn,
                    Department = new NamedRefVM { Id = j.DepartmentId, Code = j.Department.Code, NameAr = j.Department.NameAr, NameEn = j.Department.NameEn },
                    Location = new BranchRefVM { Id = j.LocationId, NameAr = j.Location.NameAr, NameEn = j.Location.NameEn, City = j.Location.City, Country = j.Location.Country },
                    ServiceStatus = j.Employee.ServiceStatus.ToString(),
                })
                .ToListAsync();
        }

        private IQueryable<EmployeeJobRecord> PickerRecords(PickerKind kind)
        {
            var context = _uow.DbContext;
            var today = HrSettings.Today;
            return kind switch
            {
                PickerKind.Work => context.EmployeeJobRecords.InForce(today),
                PickerKind.Rehire => context.EmployeeJobRecords.Current(context, today).Where(j => EndedStatuses.Contains(j.Employee.ServiceStatus)),
                _ => context.EmployeeJobRecords.Current(context, today).Where(j => j.Employee.ServiceStatus != ServiceStatus.Candidate),
            };
        }

        /// <summary>The company filter, the device's branch (device numbers), and the employee with their reports (manager).</summary>
        private async Task<IQueryable<EmployeeJobRecord>> NarrowPickerAsync(IQueryable<EmployeeJobRecord> records, PickerPurpose purpose, GetEmployeePickerVM model)
        {
            if (model.CompanyId != null)
                records = records.Where(j => j.CompanyId == model.CompanyId);
            if (purpose.Key == EmployeePickerPurposes.DeviceUser && model.LocationId != null)
                records = records.Where(j => j.LocationId == model.LocationId);
            if (purpose.Key == EmployeePickerPurposes.Manager && model.EmployeeId is int employeeId)
            {
                var excluded = await SelfAndReportsAsync(employeeId);
                records = records.Where(j => !excluded.Contains(j.EmployeeId));
            }
            return records;
        }

        private bool IsHr() =>
            _currentUser.IsSystemAdmin || _currentUser.HasAnyPermission(Permission.HrEmployee.List, Permission.HrEmployee.ViewAll);

        private IQueryable<EmployeeJobRecord> Visible(IQueryable<EmployeeJobRecord> records)
        {
            var scoped = _scope.Employees();
            return records.Where(j => scoped.Any(e => e.Id == j.EmployeeId));
        }

        /// <summary>The scope, and for the colleague purposes the employees in service of the user's own company too (never the user).</summary>
        private async Task<IQueryable<EmployeeJobRecord>> PickerVisibleAsync(IQueryable<EmployeeJobRecord> records, PickerPurpose purpose)
        {
            var own = await _scope.OwnEmployeeIdAsync();
            if (!purpose.Colleagues || own is not int ownId)
                return Visible(records);

            var scoped = _scope.Employees();
            var ownCompanies = _uow.DbContext.EmployeeJobRecords.InForce(HrSettings.Today).Where(j => j.EmployeeId == ownId).Select(j => j.CompanyId);
            return records.Where(j => j.EmployeeId != ownId && (scoped.Any(e => e.Id == j.EmployeeId) || ownCompanies.Contains(j.CompanyId)));
        }

        /// <summary>The employee and everyone under them in today's reporting chain: none of them can be their line manager.</summary>
        private async Task<HashSet<int>> SelfAndReportsAsync(int employeeId)
        {
            var links = await _uow.DbContext.EmployeeJobRecords.InForce(HrSettings.Today)
                .Where(j => j.ManagerEmployeeId != null)
                .Select(j => new { j.EmployeeId, ManagerId = j.ManagerEmployeeId!.Value })
                .ToListAsync();
            var reports = links.ToLookup(l => l.ManagerId, l => l.EmployeeId);

            var found = new HashSet<int> { employeeId };
            var next = new Queue<int>([employeeId]);
            while (next.Count > 0)
            {
                foreach (var report in reports[next.Dequeue()])
                {
                    if (found.Add(report))
                        next.Enqueue(report);
                }
            }
            return found;
        }

        private IQueryable<EmployeeJobRecord> Filter(IQueryable<EmployeeJobRecord> records, GetEmployeesVM model)
        {
            records = records.MatchingSearch(model.Search);
            if (model.ServiceStatus == null)
            {
                records = records.Where(j => ServiceStatuses.InService.Contains(j.Employee.ServiceStatus));
            }
            else
            {
                var status = Enum.Parse<ServiceStatus>(model.ServiceStatus);
                records = EndedStatuses.Contains(status) && !IsHr()
                    ? records.Where(j => false)
                    : records.Where(j => j.Employee.ServiceStatus == status);
            }

            if (model.CompanyId != null)
                records = records.Where(j => j.CompanyId == model.CompanyId);
            if (model.SectorId != null)
                records = records.Where(j => j.Department.SectorId == model.SectorId);
            if (model.DepartmentId != null)
                records = records.Where(j => j.DepartmentId == model.DepartmentId);
            if (model.PositionId != null)
                records = records.Where(j => j.PositionId == model.PositionId);
            if (model.ManagerEmployeeId != null)
                records = records.Where(j => j.ManagerEmployeeId == model.ManagerEmployeeId);
            if (model.LocationId != null)
                records = records.Where(j => j.LocationId == model.LocationId);
            if (model.EmploymentTypeId != null)
                records = records.Where(j => j.EmploymentTypeId == model.EmploymentTypeId);
            return records;
        }

        private IQueryable<EmployeeJobRecord> Sort(IQueryable<EmployeeJobRecord> records, GetEmployeesVM model)
        {
            if (string.IsNullOrWhiteSpace(model.SortBy))
                return records.OrderBy(j => j.Employee.Code).ThenBy(j => j.EmployeeId);
            if (!SortKeys.TryGetValue(model.SortBy, out var key))
                throw new InputValidationException(new Dictionary<string, string[]> { ["sortBy"] = [_localizer["InvalidFieldValue"]] });

            var descending = string.Equals(model.SortType, "desc", StringComparison.OrdinalIgnoreCase);
            return (descending ? records.OrderByDescending(key) : records.OrderBy(key)).ThenBy(j => j.EmployeeId);
        }

        private static IQueryable<EmployeeListItemVM> ToListItems(IQueryable<EmployeeJobRecord> records) =>
            records.Select(j => new EmployeeListItemVM
            {
                Id = j.EmployeeId,
                Code = j.Employee.Code,
                NameAr = j.Employee.NameAr,
                NameEn = j.Employee.NameEn,
                PhotoFileName = j.Employee.Photo != null ? j.Employee.Photo.StoredName : null,
                Company = new NamedRefVM { Id = j.CompanyId, Code = j.Company.Code, NameAr = j.Company.NameAr, NameEn = j.Company.NameEn },
                Location = new BranchRefVM { Id = j.LocationId, NameAr = j.Location.NameAr, NameEn = j.Location.NameEn, City = j.Location.City, Country = j.Location.Country },
                Sector = new NamedRefVM { Id = j.Department.SectorId, Code = j.Department.Sector.Code, NameAr = j.Department.Sector.NameAr, NameEn = j.Department.Sector.NameEn },
                Department = new NamedRefVM { Id = j.DepartmentId, Code = j.Department.Code, NameAr = j.Department.NameAr, NameEn = j.Department.NameEn },
                Position = new NamedRefVM { Id = j.PositionId, NameAr = j.Position.NameAr, NameEn = j.Position.NameEn },
                Manager = j.Manager == null ? null : new NamedRefVM { Id = j.Manager.Id, Code = j.Manager.Code, NameAr = j.Manager.NameAr, NameEn = j.Manager.NameEn },
                EmploymentType = j.EmploymentType == null ? null : new NamedRefVM { Id = j.EmploymentType.Id, NameAr = j.EmploymentType.NameAr, NameEn = j.EmploymentType.NameEn },
                HireDate = j.Employee.HireDate,
                ServiceStatus = j.Employee.ServiceStatus.ToString(),
            });

        /// <summary>The employees in service today in the departments, within the user's scope, by department.</summary>
        private async Task<ILookup<int, OrgChartEmployeeVM>> ChartEmployeesAsync(List<int> departmentIds, string? search, bool arabic)
        {
            var rows = await Visible(_uow.DbContext.EmployeeJobRecords.InForce(HrSettings.Today))
                .Where(j => departmentIds.Contains(j.DepartmentId))
                .MatchingSearch(search)
                .Select(j => new
                {
                    j.DepartmentId,
                    Employee = new OrgChartEmployeeVM
                    {
                        Id = j.EmployeeId,
                        Code = j.Employee.Code,
                        Name = arabic ? j.Employee.NameAr : j.Employee.NameEn,
                        PositionName = (arabic ? j.Position.NameAr ?? j.Position.NameEn : j.Position.NameEn ?? j.Position.NameAr)!,
                    },
                })
                .ToListAsync();
            return rows.OrderBy(r => r.Employee.Name, StringComparer.CurrentCulture).ToLookup(r => r.DepartmentId, r => r.Employee);
        }

        private async Task<ILookup<int, OrgChartVacancyVM>> ChartVacanciesAsync(List<int> departmentIds, bool arabic)
        {
            var holders = _uow.DbContext.EmployeeJobRecords.InForce(HrSettings.Today);
            var positions = await _uow.DbContext.Positions.Where(p => p.IsActive && departmentIds.Contains(p.DepartmentId))
                .Select(p => new
                {
                    p.DepartmentId,
                    PositionId = p.Id,
                    Name = (arabic ? p.NameAr ?? p.NameEn : p.NameEn ?? p.NameAr)!,
                    Open = p.ApprovedHeadcount - holders.Count(j => j.PositionId == p.Id),
                })
                .ToListAsync();
            return positions.Where(p => p.Open > 0)
                .OrderBy(p => p.Name, StringComparer.CurrentCulture)
                .ToLookup(p => p.DepartmentId, p => new OrgChartVacancyVM { PositionId = p.PositionId, PositionName = p.Name, VacantCount = p.Open });
        }

        private static OrgChartSectorVM ToChartSector(SectorTreeVM sector, ILookup<int, OrgChartEmployeeVM> people, ILookup<int, OrgChartVacancyVM> vacancies) => new()
        {
            Id = sector.Id,
            Code = sector.Code,
            Name = sector.Name,
            HeadName = sector.HeadName,
            IsActive = sector.IsActive,
            Departments = [.. sector.Departments.Select(d => new OrgChartDepartmentVM
            {
                Id = d.Id,
                Code = d.Code,
                Name = d.Name,
                ParentId = d.ParentId,
                Level = d.Level,
                HeadName = d.HeadName,
                EmployeeCount = d.EmployeeCount,
                VacantCount = d.VacantCount,
                IsActive = d.IsActive,
                Employees = [.. people[d.Id]],
                Vacancies = [.. vacancies[d.Id]],
            })],
        };

        private static IEnumerable<OrgChartRowVM> ListRows(List<OrgChartCompanyVM> companies)
        {
            foreach (var company in companies)
            {
                foreach (var sector in company.Sectors)
                {
                    var names = sector.Departments.ToDictionary(d => d.Id, d => d.Name);
                    foreach (var department in sector.Departments)
                    {
                        yield return new OrgChartRowVM
                        {
                            DepartmentId = department.Id,
                            CompanyName = company.Name,
                            SectorName = sector.Name,
                            DepartmentName = department.Name,
                            ParentDepartmentName = department.ParentId is int parentId ? names.GetValueOrDefault(parentId) : null,
                            HeadName = department.HeadName,
                            EmployeeCount = department.EmployeeCount,
                        };
                    }
                }
            }
        }
    }
}
