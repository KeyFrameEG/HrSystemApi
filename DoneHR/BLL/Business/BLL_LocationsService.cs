using BLL.Infrastructure.Employees;
using BLL.Infrastructure.Organization;
using BLL.Infrastructure.Persistence;
using BLL.Infrastructure.Settings;
using BLL.MangmentOpreation;
using BLL.Services;
using BLL.ViewModels.Organization;
using DAL.Entities.Organization;
using DAL.Seeder;
using Helper.Exceptions;
using Helper.Resources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace BLL.Business
{
    /// <summary>
    /// The branches of the companies. A branch is added only under an active company and activated only
    /// while its company is active, so an active branch never sits under an inactive company (a company
    /// with active branches is not deactivated, IOrgImpact). The company and the country are set once.
    /// The changes run under the structure lock (OrgStructureLock), like the other organization records.
    /// </summary>
    public class BLL_LocationsService : ILocationsService
    {
        private const string CompanyIdField = "companyId";

        private readonly IUnitOfWork _uow;
        private readonly IOrgNames _names;
        private readonly IOrgImpact _impact;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public BLL_LocationsService(IUnitOfWork uow, IOrgNames names, IOrgImpact impact, IStringLocalizer<SharedResource> localizer)
        {
            _uow = uow;
            _names = names;
            _impact = impact;
            _localizer = localizer;
        }

        public async Task<List<LocationVM>> GetLocationsAsync(GetLocationsVM model)
        {
            var arabic = OrgNames.IsArabicRequest();
            var jobs = _uow.DbContext.EmployeeJobRecords.InForce(HrSettings.Today);
            var query = _uow.DbContext.Locations.AsQueryable();
            if (model.CompanyId != null)
                query = query.Where(l => l.CompanyId == model.CompanyId);
            var country = Countries.Find(model.Country);
            if (country != null)
                query = query.Where(l => l.Country == country);
            if (model.IsActive != null)
                query = query.Where(l => l.IsActive == model.IsActive);

            var locations = await query
                .Select(l => new LocationVM
                {
                    Id = l.Id,
                    Name = (arabic ? l.NameAr ?? l.NameEn : l.NameEn ?? l.NameAr)!,
                    NameAr = l.NameAr,
                    NameEn = l.NameEn,
                    CompanyId = l.CompanyId,
                    CompanyName = (arabic ? l.Company.NameAr ?? l.Company.NameEn : l.Company.NameEn ?? l.Company.NameAr)!,
                    Country = l.Country,
                    City = l.City,
                    Address = l.Address,
                    Latitude = l.Latitude,
                    Longitude = l.Longitude,
                    AttendanceRadius = l.AttendanceRadius,
                    TimeZone = l.TimeZone,
                    IsActive = l.IsActive,
                    EmployeeCount = jobs.Count(j => j.LocationId == l.Id),
                })
                .OrderBy(l => l.CompanyName)
                .ThenBy(l => l.Name)
                .ToListAsync();

            foreach (var location in locations)
                location.CountryName = _localizer["Country_" + location.Country];
            return locations;
        }

        public async Task<int> AddLocationAsync(AddLocationVM model)
        {
            var location = new Location();
            await SaveLocationAsync(async () =>
            {
                if (!await _uow.DbContext.Companies.AnyAsync(c => c.Id == model.CompanyId && c.IsActive))
                    throw new InputValidationException(new Dictionary<string, string[]> { [CompanyIdField] = [_localizer["CompanyNotAvailable"]] });

                location.CompanyId = model.CompanyId;
                location.Country = Countries.Find(model.Country)!;
                location.TimeZone = Countries.TimeZoneOf(location.Country);
                await ApplyAsync(location, model);
                _uow.DbContext.Locations.Add(location);
            });
            return location.Id;
        }

        public Task EditLocationAsync(EditLocationVM model) =>
            SaveLocationAsync(async () =>
            {
                var location = await _uow.DbContext.Locations.AsTracking().FirstOrDefaultAsync(l => l.Id == model.Id)
                    ?? throw new NotFoundException();
                await ApplyAsync(location, model);
            });

        /// <summary>
        /// A branch is activated only while its company is active, and a branch with employees is not
        /// deactivated: 409 with its impact, so the screen shows whom to transfer first.
        /// </summary>
        public Task SetLocationActiveAsync(SetLocationActiveVM model) =>
            _uow.InTransactionAsync(async () =>
            {
                await OrgStructureLock.AcquireAsync(_uow);
                var location = await _uow.DbContext.Locations.AsTracking().Include(l => l.Company).FirstOrDefaultAsync(l => l.Id == model.Id)
                    ?? throw new NotFoundException();
                if (location.IsActive == model.IsActive)
                    return;

                if (model.IsActive && !location.Company.IsActive)
                    throw new ConflictException("LocationCompanyInactive");
                if (!model.IsActive)
                {
                    var impact = await _impact.LocationAsync(location.Id);
                    if (!impact.CanDeactivate)
                        throw new ConflictException("LocationInUse", impact);
                }

                location.IsActive = model.IsActive;
                await _uow.SaveChangesAsync();
            });

        public Task<LocationImpactVM> GetLocationImpactAsync(GetLocationVM model) => _impact.LocationAsync(model.Id);

        /// <summary>
        /// A name taken by another request between the check and the save is refused by the unique
        /// indexes; the structure lock keeps the company's state true until the save.
        /// </summary>
        private async Task SaveLocationAsync(Func<Task> change)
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
                throw new ConflictException("LocationNameExists");
            }
        }

        /// <summary>The validator has checked every field; a time zone not sent keeps the branch's own.</summary>
        private async Task ApplyAsync(Location location, LocationDetailsVM model)
        {
            var names = await _names.CheckAsync(model.NameAr, model.NameEn);
            var nameTaken = await _uow.DbContext.Locations.AnyAsync(l => l.Id != location.Id && l.CompanyId == location.CompanyId
                && ((names.NameAr != null && l.NameAr == names.NameAr) || (names.NameEn != null && l.NameEn == names.NameEn)));
            if (nameTaken)
                throw new ConflictException("LocationNameExists");

            location.NameAr = names.NameAr;
            location.NameEn = names.NameEn;
            location.City = model.City!.Trim();
            location.Address = model.Address!.Trim();
            location.Latitude = model.Latitude!.Value;
            location.Longitude = model.Longitude!.Value;
            location.AttendanceRadius = model.AttendanceRadius!.Value;
            location.TimeZone = TimeZones.Find(model.TimeZone) ?? location.TimeZone;
        }
    }
}
