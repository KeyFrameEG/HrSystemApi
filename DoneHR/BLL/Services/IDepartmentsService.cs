using BLL.ViewModels.Organization;
using Helper;

namespace BLL.Services
{
    public interface IDepartmentsService : IScopedService
    {
        Task<List<DepartmentVM>> GetDepartmentsAsync(GetDepartmentsVM model);
        Task<List<SectorTreeVM>> GetDepartmentTreeAsync(GetDepartmentTreeVM model);
        Task<int> AddDepartmentAsync(AddDepartmentVM model);
        Task EditDepartmentAsync(EditDepartmentVM model);
        Task SetDepartmentActiveAsync(SetDepartmentActiveVM model);
        Task<DepartmentImpactVM> GetDepartmentImpactAsync(GetImpactVM model);
        Task<List<CostCenterVM>> GetCostCentersAsync(GetCostCentersVM model);
        Task<int> SaveCostCenterAsync(SaveCostCenterVM model);
    }
}
