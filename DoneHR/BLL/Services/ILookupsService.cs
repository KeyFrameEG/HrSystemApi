using BLL.ViewModels.Lookups;
using Helper;

namespace BLL.Services
{
    public interface ILookupsService : IScopedService
    {
        Task<List<LookupCategoryVM>> GetCategoriesAsync();
        Task<List<LookupVM>> GetLookupsAsync(GetLookupsVM model);
        Task<int> AddLookupAsync(AddLookupVM model);
        Task EditLookupAsync(EditLookupVM model);
        Task SetActiveAsync(SetLookupActiveVM model);
    }
}
