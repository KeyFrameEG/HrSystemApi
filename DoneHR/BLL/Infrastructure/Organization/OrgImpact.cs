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
    /// Each later part counts its own records here (cost centers, branches, departments, employees).
    /// </summary>
    public interface IOrgImpact : IScopedService
    {
        /// <summary>404 when the company does not exist.</summary>
        Task<CompanyImpactVM> CompanyAsync(int companyId);
    }

    public class OrgImpact : IOrgImpact
    {
        public const string Sectors = "Sectors";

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
            var impact = new CompanyImpactVM
            {
                Sectors = await sectors.CountAsync(),
                ActiveSectors = await sectors.CountAsync(s => s.IsActive),
            };
            AddBlocker(impact.Blockers, Sectors, impact.ActiveSectors, "ImpactStepSectors");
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
