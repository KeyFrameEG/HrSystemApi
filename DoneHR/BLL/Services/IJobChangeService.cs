using BLL.ViewModels.Employees;
using Helper;

namespace BLL.Services
{
    public interface IJobChangeService : IScopedService
    {
        Task<JobChangePreviewVM> PreviewAsync(JobChangeVM model);
        Task<JobChangeSavedVM> SaveAsync(JobChangeVM model);
        Task<List<ScheduledJobChangeVM>> GetScheduledAsync(GetScheduledChangesVM model);
        Task CancelAsync(JobChangeIdVM model);
    }
}
