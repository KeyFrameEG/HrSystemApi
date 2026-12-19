using BLL.ViewModels.Employees;
using Helper;

namespace BLL.Services
{
    public interface IOnboardingService : IScopedService
    {
        Task<List<OnboardingTemplateItemVM>> GetTemplateAsync();
        Task<List<OnboardingTemplateItemVM>> SaveTemplateAsync(SaveOnboardingTemplateVM model);
        Task<OnboardingChecklistVM> GetChecklistAsync(int employeeId);
        Task<OnboardingItemVM> UpdateItemAsync(UpdateOnboardingItemVM model);
        Task<(List<OnboardingItemVM> Items, int TotalCount)> GetMyItemsAsync(GetMyOnboardingItemsVM model);
    }
}
