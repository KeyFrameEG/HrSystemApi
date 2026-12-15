using BLL.ViewModels.Organization;
using Helper;

namespace BLL.Services
{
    public interface IOrgService : IScopedService
    {
        Task<List<CompanyListItemVM>> GetCompaniesAsync(GetCompaniesVM model);
        Task<CompanyVM> GetCompanyAsync(GetCompanyVM model);
        Task<int> AddCompanyAsync(AddCompanyVM model);
        Task EditCompanyAsync(EditCompanyVM model);
        Task SetCompanyActiveAsync(SetCompanyActiveVM model);
        Task<CompanyImpactVM> GetCompanyImpactAsync(GetCompanyVM model);
        Task<List<SectorVM>> GetSectorsAsync(GetSectorsVM model);
        Task<int> AddSectorAsync(AddSectorVM model);
        Task EditSectorAsync(EditSectorVM model);
        Task SetSectorActiveAsync(SetSectorActiveVM model);
        Task<SectorImpactVM> GetSectorImpactAsync(GetImpactVM model);
    }
}
