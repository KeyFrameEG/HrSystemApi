using API.Filters;
using BLL.Services;
using BLL.ViewModels.Employees;
using Helper;
using Helper.Auth;
using Helper.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace API.Controllers
{
    /// <summary>
    /// Onboarding checklists (screen ش11): the template for HrOnboarding.Manage; a checklist, an item's update,
    /// and one's own items for every signed-in user, the service deciding which items each one may see.
    /// </summary>
    [ApiController]
    [Phase(3)]
    [Route("api/[controller]/[action]")]
    [Authorize]
    public class OnboardingController : ControllerBase
    {
        private readonly IOnboardingService _onboarding;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public OnboardingController(IOnboardingService onboarding, IStringLocalizer<SharedResource> localizer)
        {
            _onboarding = onboarding;
            _localizer = localizer;
        }

        [HttpGet]
        [Authorize(Permission.HrOnboarding.Manage)]
        public async Task<RequestResponse<List<OnboardingTemplateItemVM>>> GetTemplates()
        {
            var items = await _onboarding.GetTemplateAsync();
            return new() { IsDone = true, Message = _localizer["RequestSucceeded"], Data = items, TotalCount = items.Count };
        }

        [HttpPost]
        [Authorize(Permission.HrOnboarding.Manage)]
        public async Task<RequestResponse<List<OnboardingTemplateItemVM>>> SaveTemplate(SaveOnboardingTemplateVM model)
        {
            var items = await _onboarding.SaveTemplateAsync(model);
            return new() { IsDone = true, Message = _localizer["OnboardingTemplateSaved"], Data = items, TotalCount = items.Count };
        }

        [HttpGet]
        public async Task<RequestResponse<OnboardingChecklistVM>> GetChecklist([FromQuery] GetOnboardingChecklistVM model)
        {
            var checklist = await _onboarding.GetChecklistAsync(model.EmployeeId);
            return new() { IsDone = true, Message = _localizer["RequestSucceeded"], Data = checklist };
        }

        [HttpPost]
        public async Task<RequestResponse<OnboardingItemVM>> UpdateItem([FromForm] UpdateOnboardingItemVM model)
        {
            var item = await _onboarding.UpdateItemAsync(model);
            return new() { IsDone = true, Message = _localizer["OnboardingItemUpdated"], Data = item, OutId = item.Id };
        }

        [HttpPost]
        public async Task<RequestResponse<List<OnboardingItemVM>>> GetMyItems(GetMyOnboardingItemsVM model)
        {
            var (items, totalCount) = await _onboarding.GetMyItemsAsync(model);
            return new() { IsDone = true, Message = _localizer["RequestSucceeded"], Data = items, TotalCount = totalCount };
        }
    }
}
