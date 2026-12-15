using BLL.Infrastructure.Employees;
using BLL.Infrastructure.Files;
using BLL.Infrastructure.Organization;
using BLL.Infrastructure.Persistence;
using BLL.Infrastructure.Settings;
using BLL.MangmentOpreation;
using BLL.Services;
using BLL.ViewModels.Organization;
using DAL.Config.Organization;
using DAL.Entities.Organization;
using Helper.Exceptions;
using Helper.Resources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace BLL.Business
{
    /// <summary>
    /// The companies and their sectors. Codes are unique in the installation, company names too, and
    /// sector names inside their company. Records are deactivated, never deleted, and not while active
    /// records under them still use them; a change that depends on another record's state runs under
    /// the structure lock.
    /// </summary>
    public class BLL_OrgService : IOrgService
    {
        private const string CompanyIdField = "companyId";
        private const string HeadEmployeeIdField = "headEmployeeId";

        private readonly IUnitOfWork _uow;
        private readonly IOrgNames _names;
        private readonly IOrgImpact _impact;
        private readonly IFileStore _files;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public BLL_OrgService(IUnitOfWork uow, IOrgNames names, IOrgImpact impact, IFileStore files, IStringLocalizer<SharedResource> localizer)
        {
            _uow = uow;
            _names = names;
            _impact = impact;
            _files = files;
            _localizer = localizer;
        }

        public async Task<List<CompanyListItemVM>> GetCompaniesAsync(GetCompaniesVM model)
        {
            var arabic = OrgNames.IsArabicRequest();
            var jobs = _uow.DbContext.EmployeeJobRecords.InForce(HrSettings.Today);
            var companies = await _uow.DbContext.Companies
                .Where(c => model.IncludeInactive || c.IsActive)
                .Select(c => new CompanyListItemVM
                {
                    Id = c.Id,
                    Code = c.Code,
                    Name = (arabic ? c.NameAr ?? c.NameEn : c.NameEn ?? c.NameAr)!,
                    NameAr = c.NameAr,
                    NameEn = c.NameEn,
                    HeadquartersCity = c.HeadquartersCity,
                    IsActive = c.IsActive,
                    SectorCount = _uow.DbContext.Sectors.Count(s => s.CompanyId == c.Id && s.IsActive),
                    SectorNames = _uow.DbContext.Sectors
                        .Where(s => s.CompanyId == c.Id && s.IsActive)
                        .Select(s => (arabic ? s.NameAr ?? s.NameEn : s.NameEn ?? s.NameAr)!)
                        .OrderBy(name => name)
                        .ToList(),
                    Branches = _uow.DbContext.Locations
                        .Where(l => l.CompanyId == c.Id && l.IsActive)
                        .Select(l => new CompanyBranchVM
                        {
                            Id = l.Id,
                            Name = (arabic ? l.NameAr ?? l.NameEn : l.NameEn ?? l.NameAr)!,
                            City = l.City,
                            Country = l.Country,
                        })
                        .OrderBy(b => b.Name)
                        .ToList(),
                    EmployeeCount = jobs.Count(j => j.CompanyId == c.Id),
                })
                .OrderBy(c => c.Name)
                .ToListAsync();

            foreach (var branch in companies.SelectMany(c => c.Branches))
                branch.CountryName = _localizer["Country_" + branch.Country];
            return companies;
        }

        public async Task<CompanyVM> GetCompanyAsync(GetCompanyVM model)
        {
            var arabic = OrgNames.IsArabicRequest();
            return await _uow.DbContext.Companies
                .Where(c => c.Id == model.Id)
                .Select(c => new CompanyVM
                {
                    Id = c.Id,
                    Code = c.Code,
                    Name = (arabic ? c.NameAr ?? c.NameEn : c.NameEn ?? c.NameAr)!,
                    NameAr = c.NameAr,
                    NameEn = c.NameEn,
                    HeadquartersCity = c.HeadquartersCity,
                    IsActive = c.IsActive,
                    LogoName = c.LogoFile != null ? c.LogoFile.StoredName : null,
                    LogoOriginalName = c.LogoFile != null ? c.LogoFile.OriginalName : null,
                    PrintHeaderAr = c.PrintHeaderAr,
                    PrintHeaderEn = c.PrintHeaderEn,
                    PrintFooterAr = c.PrintFooterAr,
                    PrintFooterEn = c.PrintFooterEn,
                })
                .FirstOrDefaultAsync()
                ?? throw new NotFoundException();
        }

        /// <summary>The logo's folder is named by the company id, so the company is saved first and the logo after it, in one transaction.</summary>
        public async Task<int> AddCompanyAsync(AddCompanyVM model)
        {
            var company = new Company();
            await _uow.InTransactionAsync(async () =>
            {
                await ApplyAsync(company, model);
                _uow.DbContext.Companies.Add(company);
                await SaveCompanyAsync();

                if (model.Logo != null)
                {
                    company.LogoFile = await _files.AddAsync(new FileUpload(model.Logo, UploadKind.Image, FileArea.Company, company.Id));
                    await _uow.SaveChangesAsync();
                }
            });
            return company.Id;
        }

        /// <summary>A replaced or removed logo is soft deleted: its file stays for the letters already issued with it.</summary>
        public async Task EditCompanyAsync(EditCompanyVM model)
        {
            var company = await _uow.DbContext.Companies.AsTracking().Include(c => c.LogoFile).FirstOrDefaultAsync(c => c.Id == model.Id)
                ?? throw new NotFoundException();
            await ApplyAsync(company, model);

            if (model.Logo != null || model.RemoveLogo)
            {
                if (company.LogoFile != null)
                    company.LogoFile.IsDeleted = true;
                company.LogoFile = model.Logo == null
                    ? null
                    : await _files.AddAsync(new FileUpload(model.Logo, UploadKind.Image, FileArea.Company, company.Id));
            }

            await SaveCompanyAsync();
        }

        /// <summary>
        /// A company is deactivated only when nothing active uses it (its impact has no blockers), and
        /// never the last active one: the installation always has a company to work in.
        /// </summary>
        public async Task SetCompanyActiveAsync(SetCompanyActiveVM model)
        {
            await _uow.InTransactionAsync(async () =>
            {
                await OrgStructureLock.AcquireAsync(_uow);
                var company = await _uow.DbContext.Companies.AsTracking().FirstOrDefaultAsync(c => c.Id == model.Id)
                    ?? throw new NotFoundException();
                if (company.IsActive == model.IsActive)
                    return;

                if (!model.IsActive)
                {
                    var impact = await _impact.CompanyAsync(company.Id);
                    if (!impact.CanDeactivate)
                        throw new ConflictException("CompanyInUse", impact);
                    if (!await _uow.DbContext.Companies.AnyAsync(c => c.Id != company.Id && c.IsActive))
                        throw new ConflictException("LastActiveCompany");
                }

                company.IsActive = model.IsActive;
                await _uow.SaveChangesAsync();
            });
        }

        public Task<CompanyImpactVM> GetCompanyImpactAsync(GetCompanyVM model) => _impact.CompanyAsync(model.Id);

        public async Task<List<SectorVM>> GetSectorsAsync(GetSectorsVM model)
        {
            var arabic = OrgNames.IsArabicRequest();
            var jobs = _uow.DbContext.EmployeeJobRecords.InForce(HrSettings.Today);
            return await _uow.DbContext.Sectors
                .Where(s => model.IncludeInactive || s.IsActive)
                .Where(s => model.CompanyId == null || s.CompanyId == model.CompanyId)
                .Select(s => new SectorVM
                {
                    Id = s.Id,
                    CompanyId = s.CompanyId,
                    CompanyName = (arabic ? s.Company.NameAr ?? s.Company.NameEn : s.Company.NameEn ?? s.Company.NameAr)!,
                    Code = s.Code,
                    Name = (arabic ? s.NameAr ?? s.NameEn : s.NameEn ?? s.NameAr)!,
                    NameAr = s.NameAr,
                    NameEn = s.NameEn,
                    IsActive = s.IsActive,
                    DepartmentCount = _uow.DbContext.Departments.Count(d => d.SectorId == s.Id),
                    HeadEmployeeId = s.HeadEmployeeId,
                    HeadName = s.HeadEmployee == null ? null : arabic ? s.HeadEmployee.NameAr : s.HeadEmployee.NameEn,
                    EmployeeCount = jobs.Count(j => j.Department.SectorId == s.Id),
                })
                .OrderBy(s => s.CompanyName)
                .ThenBy(s => s.Name)
                .ToListAsync();
        }

        public async Task<int> AddSectorAsync(AddSectorVM model)
        {
            var sector = new Sector();
            await _uow.InTransactionAsync(async () =>
            {
                await OrgStructureLock.AcquireAsync(_uow);
                await ApplyAsync(sector, model);
                _uow.DbContext.Sectors.Add(sector);
                await SaveSectorAsync();
            });
            return sector.Id;
        }

        public async Task EditSectorAsync(EditSectorVM model)
        {
            await _uow.InTransactionAsync(async () =>
            {
                await OrgStructureLock.AcquireAsync(_uow);
                var sector = await _uow.DbContext.Sectors.AsTracking().FirstOrDefaultAsync(s => s.Id == model.Id)
                    ?? throw new NotFoundException();
                await ApplyAsync(sector, model);
                await SaveSectorAsync();
            });
        }

        /// <summary>
        /// A sector is activated only under an active company. A sector with active departments is not
        /// deactivated: 409 with its impact, so the screen shows what to move first.
        /// </summary>
        public async Task SetSectorActiveAsync(SetSectorActiveVM model)
        {
            await _uow.InTransactionAsync(async () =>
            {
                await OrgStructureLock.AcquireAsync(_uow);
                var sector = await _uow.DbContext.Sectors.AsTracking().Include(s => s.Company).FirstOrDefaultAsync(s => s.Id == model.Id)
                    ?? throw new NotFoundException();
                if (sector.IsActive == model.IsActive)
                    return;

                if (model.IsActive && !sector.Company.IsActive)
                    throw new ConflictException("SectorCompanyInactive");

                if (!model.IsActive)
                {
                    var impact = await _impact.SectorAsync(sector.Id);
                    if (!impact.CanDeactivate)
                        throw new ConflictException("SectorInUse", impact);
                }

                sector.IsActive = model.IsActive;
                await _uow.SaveChangesAsync();
            });
        }

        public Task<SectorImpactVM> GetSectorImpactAsync(GetImpactVM model) => _impact.SectorAsync(model.Id);

        private async Task ApplyAsync(Company company, AddCompanyVM model)
        {
            var names = await _names.CheckAsync(model.NameAr, model.NameEn);
            company.NameAr = names.NameAr;
            company.NameEn = names.NameEn;
            company.Code = model.Code.Trim();
            company.HeadquartersCity = OrgNames.TrimToNull(model.HeadquartersCity);
            company.PrintHeaderAr = OrgNames.TrimToNull(model.PrintHeaderAr);
            company.PrintHeaderEn = OrgNames.TrimToNull(model.PrintHeaderEn);
            company.PrintFooterAr = OrgNames.TrimToNull(model.PrintFooterAr);
            company.PrintFooterEn = OrgNames.TrimToNull(model.PrintFooterEn);

            if (await _uow.DbContext.Companies.AnyAsync(c => c.Id != company.Id && c.Code == company.Code))
                throw new ConflictException("CompanyCodeExists");

            var nameTaken = await _uow.DbContext.Companies.AnyAsync(c => c.Id != company.Id
                && ((company.NameAr != null && c.NameAr == company.NameAr) || (company.NameEn != null && c.NameEn == company.NameEn)));
            if (nameTaken)
                throw new ConflictException("CompanyNameExists");
        }

        /// <summary>
        /// The chosen company must exist and be active; a sector that keeps its current company may be
        /// edited even when that company is inactive (an inactive sector of an inactive company). A
        /// sector with departments stays in its company, because its departments' cost centers are of
        /// that company.
        /// </summary>
        private async Task ApplyAsync(Sector sector, AddSectorVM model)
        {
            var names = await _names.CheckAsync(model.NameAr, model.NameEn);
            var keepsCompany = sector.Id != 0 && sector.CompanyId == model.CompanyId;
            if (!keepsCompany && !await _uow.DbContext.Companies.AnyAsync(c => c.Id == model.CompanyId && c.IsActive))
                throw CompanyFieldError("CompanyNotAvailable");
            if (!keepsCompany && sector.Id != 0 && await _uow.DbContext.Departments.AnyAsync(d => d.SectorId == sector.Id))
                throw CompanyFieldError("SectorCompanyLocked");
            var headChanged = model.HeadEmployeeId != null && (sector.Id == 0 || model.HeadEmployeeId != sector.HeadEmployeeId);
            if (headChanged && !await _uow.DbContext.CanHeadAsync(model.HeadEmployeeId!.Value, model.CompanyId))
                throw new InputValidationException(new Dictionary<string, string[]> { [HeadEmployeeIdField] = [_localizer["HeadNotAvailable"]] });

            sector.CompanyId = model.CompanyId;
            sector.NameAr = names.NameAr;
            sector.NameEn = names.NameEn;
            sector.Code = model.Code.Trim();
            sector.HeadEmployeeId = model.HeadEmployeeId;

            if (await _uow.DbContext.Sectors.AnyAsync(s => s.Id != sector.Id && s.Code == sector.Code))
                throw new ConflictException("SectorCodeExists");

            var nameTaken = await _uow.DbContext.Sectors.AnyAsync(s => s.Id != sector.Id && s.CompanyId == sector.CompanyId
                && ((sector.NameAr != null && s.NameAr == sector.NameAr) || (sector.NameEn != null && s.NameEn == sector.NameEn)));
            if (nameTaken)
                throw new ConflictException("SectorNameExists");
        }

        private InputValidationException CompanyFieldError(string messageKey) =>
            new(new Dictionary<string, string[]> { [CompanyIdField] = [_localizer[messageKey]] });

        /// <summary>A code or name taken by another request between the check and the save is refused by the unique indexes.</summary>
        private async Task SaveCompanyAsync()
        {
            try
            {
                await _uow.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (exception.IsUniqueViolation())
            {
                throw new ConflictException(exception.IsUniqueViolation(CompanyConfig.CodeIndex) ? "CompanyCodeExists" : "CompanyNameExists");
            }
        }

        private async Task SaveSectorAsync()
        {
            try
            {
                await _uow.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (exception.IsUniqueViolation())
            {
                throw new ConflictException(exception.IsUniqueViolation(SectorConfig.CodeIndex) ? "SectorCodeExists" : "SectorNameExists");
            }
        }
    }
}
