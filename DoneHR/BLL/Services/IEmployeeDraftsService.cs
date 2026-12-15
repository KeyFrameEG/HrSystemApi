using BLL.ViewModels.Employees;
using Helper;

namespace BLL.Services
{
    public interface IEmployeeDraftsService : IScopedService
    {
        Task<List<DraftListItemVM>> GetDraftsAsync();
        Task<EmployeeDraftVM> GetDraftAsync(DraftIdVM model);

        /// <summary>The draft's id: the new one, or the one saved again.</summary>
        Task<int> SaveDraftAsync(SaveDraftVM model);

        Task DeleteDraftAsync(DraftIdVM model);
    }
}
