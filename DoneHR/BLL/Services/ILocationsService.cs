using BLL.ViewModels.Organization;
using Helper;

namespace BLL.Services
{
    public interface ILocationsService : IScopedService
    {
        Task<List<LocationVM>> GetLocationsAsync(GetLocationsVM model);
        Task<int> AddLocationAsync(AddLocationVM model);
        Task EditLocationAsync(EditLocationVM model);
        Task SetLocationActiveAsync(SetLocationActiveVM model);
        Task<LocationImpactVM> GetLocationImpactAsync(GetLocationVM model);
    }
}
