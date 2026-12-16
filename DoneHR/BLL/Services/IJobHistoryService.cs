using BLL.ViewModels.Employees;
using Helper;

namespace BLL.Services
{
    public interface IJobHistoryService : IScopedService
    {
        Task<List<JobHistoryItemVM>> GetHistoryAsync(GetHistoryVM model);
    }
}
