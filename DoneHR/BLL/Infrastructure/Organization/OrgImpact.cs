using BLL.MangmentOpreation;
using BLL.ViewModels.Organization;
using Helper;
using Helper.Exceptions;
using Helper.Resources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace BLL.Infrastructure.Organization
{
    /// <summary>
    /// What still uses an organization record, and what must be handled before it is deactivated.
    /// Each later part counts its own records here (employees, devices).
    /// </summary>
    public interface IOrgImpact : IScopedService
    {
        /// <summary>404 when the company does not exist.</summary>
        Task<CompanyImpactVM> CompanyAsync(int companyId);

        /// <summary>404 when the sector does not exist.</summary>
        Task<SectorImpactVM> SectorAsync(int sectorId);

        /// <summary>404 when the department does not exist.</summary>
        Task<DepartmentImpactVM> DepartmentAsync(int departmentId);
    }

    public class OrgImpact : IOrgImpact
    {
        public const string Sectors = "Sectors";
        public const string CostCenters = "CostCenters";
        public const string Locations = "Locations";
        public const string Departments = "Departments";
        public const string SubDepartments = "SubDepartments";
        public const string Positions = "Positions";
        public const string Employees = "Employees";

        private readonly IUnitOfWork _uow;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public OrgImpact(IUnitOfWork uow, IStringLocalizer<SharedResource> localizer)
        {
            _uow = uow;
            _localizer = localizer;
        }

        public async Task<CompanyImpactVM> CompanyAsync(int companyId)
        {
            if (!await _uow.DbContext.Companies.AnyAsync(c => c.Id == companyId))
                throw new NotFoundException();

            var sectors = _uow.DbContext.Sectors.Where(s => s.CompanyId == companyId);
            var costCenters = _uow.DbContext.CostCenters.Where(c => c.CompanyId == companyId);
            var locations = _uow.DbContext.Locations.Where(l => l.CompanyId == companyId);
            var impact = new CompanyImpactVM
            {
                Sectors = await sectors.CountAsync(),
                ActiveSectors = await sectors.CountAsync(s => s.IsActive),
                CostCenters = await costCenters.CountAsync(),
                ActiveCostCenters = await costCenters.CountAsync(c => c.IsActive),
                Locations = await locations.CountAsync(),
                ActiveLocations = await locations.CountAsync(l => l.IsActive),
            };
            AddBlocker(impact.Blockers, Sectors, impact.ActiveSectors, "ImpactStepSectors");
            AddBlocker(impact.Blockers, CostCenters, impact.ActiveCostCenters, "ImpactStepCostCenters");
            AddBlocker(impact.Blockers, Locations, impact.ActiveLocations, "ImpactStepLocations");
            impact.CanDeactivate = impact.Blockers.Count == 0;
            return impact;
        }

        public async Task<SectorImpactVM> SectorAsync(int sectorId)
        {
            if (!await _uow.DbContext.Sectors.AnyAsync(s => s.Id == sectorId))
                throw new NotFoundException();

            var departments = _uow.DbContext.Departments.Where(d => d.SectorId == sectorId);
            var impact = new SectorImpactVM
            {
                Departments = await departments.CountAsync(),
                ActiveDepartments = await departments.CountAsync(d => d.IsActive),
            };
            AddBlocker(impact.Blockers, Departments, impact.ActiveDepartments, "ImpactStepDepartments");
            impact.CanDeactivate = impact.Blockers.Count == 0;
            return impact;
        }

        public async Task<DepartmentImpactVM> DepartmentAsync(int departmentId)
        {
            if (!await _uow.DbContext.Departments.AnyAsync(d => d.Id == departmentId))
                throw new NotFoundException();

            var children = _uow.DbContext.Departments.Where(d => d.ParentDepartmentId == departmentId);
            var impact = new DepartmentImpactVM
            {
                Positions = await _uow.DbContext.Positions.CountAsync(p => p.DepartmentId == departmentId && p.IsActive),
                SubDepartments = await children.CountAsync(),
                ActiveSubDepartments = await children.CountAsync(d => d.IsActive),
            };
            AddBlocker(impact.Blockers, Employees, impact.Employees, "ImpactStepEmployees");
            AddBlocker(impact.Blockers, Positions, impact.Positions, "ImpactStepPositions");
            AddBlocker(impact.Blockers, SubDepartments, impact.ActiveSubDepartments, "ImpactStepSubDepartments");
            impact.CanDeactivate = impact.Blockers.Count == 0;
            return impact;
        }

        private void AddBlocker(List<ImpactBlockerVM> blockers, string type, int count, string stepKey)
        {
            if (count > 0)
                blockers.Add(new ImpactBlockerVM { Type = type, Count = count, Step = _localizer[stepKey, count] });
        }
    }
}
