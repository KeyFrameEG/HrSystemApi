using BLL.ViewModels.Employees;
using Helper;

namespace BLL.Services
{
    public interface IAssetsService : IScopedService
    {
        Task<(List<AssetVM> Assets, int TotalCount)> GetAssetsAsync(GetAssetsVM model);
        Task<AssetVM> SaveAssetAsync(SaveAssetVM model);
        Task<(List<AssetAssignmentVM> Assignments, int TotalCount)> GetAssignmentsAsync(GetAssignmentsVM model);
        Task<AssetAssignmentVM> AssignAsync(AssignAssetVM model);
        Task<AssetAssignmentVM> ReturnAsync(ReturnAssetVM model);
    }
}
