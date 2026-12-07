using System.Globalization;
using BLL.Infrastructure.Persistence;
using BLL.MangmentOpreation;
using BLL.Services;
using BLL.ViewModels.Lookups;
using DAL.Entities.Lookups;
using DAL.Seeder;
using Helper.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BLL.Business
{
    /// <summary>
    /// The reference lists of the lookups tab. Categories are seeded only. A value is added only to a
    /// category that allows custom values, and its names are unique in its category. A system value cannot
    /// be deactivated; nothing is ever deleted.
    /// </summary>
    public class BLL_LookupsService : ILookupsService
    {
        private readonly IUnitOfWork _uow;

        public BLL_LookupsService(IUnitOfWork uow)
        {
            _uow = uow;
        }

        public async Task<List<LookupCategoryVM>> GetCategoriesAsync()
        {
            var arabic = IsArabicRequest();
            return await _uow.DbContext.LookupCategories
                .OrderBy(c => c.SortOrder)
                .Select(c => new LookupCategoryVM
                {
                    Key = c.SystemKey!,
                    Name = arabic ? c.NameAr : c.NameEn,
                    NameAr = c.NameAr,
                    NameEn = c.NameEn,
                    AllowsCustomValues = c.AllowsCustomValues,
                    ValuesCount = c.Values.Count,
                    ActiveValuesCount = c.Values.Count(v => v.IsActive),
                })
                .ToListAsync();
        }

        public async Task<List<LookupVM>> GetLookupsAsync(GetLookupsVM model)
        {
            var category = await FindCategoryAsync(model.Category);
            var country = Countries.Find(model.Country);
            var arabic = IsArabicRequest();
            return await _uow.DbContext.Lookups
                .Where(l => l.CategoryId == category.Id && (model.IncludeInactive || l.IsActive))
                .Where(l => country == null || l.CountryCode == null || l.CountryCode == country)
                .OrderBy(l => l.SortOrder)
                .ThenBy(l => arabic ? l.NameAr : l.NameEn)
                .Select(l => new LookupVM
                {
                    Id = l.Id,
                    SystemKey = l.SystemKey,
                    Name = arabic ? l.NameAr : l.NameEn,
                    NameAr = l.NameAr,
                    NameEn = l.NameEn,
                    IsSystem = l.IsSystem,
                    IsActive = l.IsActive,
                    SortOrder = l.SortOrder,
                    CountryCode = l.CountryCode,
                })
                .ToListAsync();
        }

        public async Task<int> AddLookupAsync(AddLookupVM model)
        {
            var category = await FindCategoryAsync(model.Category);
            if (!category.AllowsCustomValues)
                throw new ConflictException("LookupCategoryFixed");

            var lookup = new Lookup
            {
                CategoryId = category.Id,
                NameAr = model.NameAr.Trim(),
                NameEn = model.NameEn.Trim(),
                CountryCode = Countries.Find(model.CountryCode),
            };
            await EnsureNamesFreeAsync(lookup);
            var lastSortOrder = await _uow.DbContext.Lookups.Where(l => l.CategoryId == category.Id).MaxAsync(l => (int?)l.SortOrder);
            lookup.SortOrder = (lastSortOrder ?? 0) + 1;

            _uow.DbContext.Lookups.Add(lookup);
            await SaveNamesAsync();
            return lookup.Id;
        }

        public async Task EditLookupAsync(EditLookupVM model)
        {
            var lookup = await FindLookupAsync(model.Id);
            lookup.NameAr = model.NameAr.Trim();
            lookup.NameEn = model.NameEn.Trim();
            lookup.SortOrder = model.SortOrder;
            lookup.CountryCode = Countries.Find(model.CountryCode);
            await EnsureNamesFreeAsync(lookup);
            await SaveNamesAsync();
        }

        public async Task SetActiveAsync(SetLookupActiveVM model)
        {
            var lookup = await FindLookupAsync(model.Id);
            if (lookup.IsActive == model.IsActive)
                return;
            if (lookup.IsSystem && !model.IsActive)
                throw new ConflictException("SystemLookupCannotBeDeactivated");

            lookup.IsActive = model.IsActive;
            await _uow.SaveChangesAsync();
        }

        private static bool IsArabicRequest() => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";

        private async Task<LookupCategory> FindCategoryAsync(string key) =>
            await _uow.DbContext.LookupCategories.FirstOrDefaultAsync(c => c.SystemKey == key.Trim())
            ?? throw new NotFoundException();

        private async Task<Lookup> FindLookupAsync(int id) =>
            await _uow.DbContext.Lookups.AsTracking().FirstOrDefaultAsync(l => l.Id == id)
            ?? throw new NotFoundException();

        private async Task EnsureNamesFreeAsync(Lookup lookup)
        {
            var taken = await _uow.DbContext.Lookups.AnyAsync(l =>
                l.CategoryId == lookup.CategoryId && l.Id != lookup.Id && (l.NameAr == lookup.NameAr || l.NameEn == lookup.NameEn));
            if (taken)
                throw new ConflictException("LookupNameExists");
        }

        /// <summary>A name taken by another request between the check and the save is refused by the unique name indexes.</summary>
        private async Task SaveNamesAsync()
        {
            try
            {
                await _uow.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (exception.IsUniqueViolation())
            {
                throw new ConflictException("LookupNameExists");
            }
        }
    }
}
