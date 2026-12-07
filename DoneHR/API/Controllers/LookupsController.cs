using BLL.Services;
using BLL.ViewModels.Lookups;
using Helper;
using Helper.Auth;
using Helper.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace API.Controllers
{
    /// <summary>Reference lists: any signed-in user reads them (dropdowns); the lookups tab of the HR settings changes them.</summary>
    [ApiController]
    [Route("api/[controller]/[action]")]
    public class LookupsController : ControllerBase
    {
        private readonly ILookupsService _lookups;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public LookupsController(ILookupsService lookups, IStringLocalizer<SharedResource> localizer)
        {
            _lookups = lookups;
            _localizer = localizer;
        }

        [HttpGet]
        public async Task<RequestResponse<List<LookupVM>>> GetLookups([FromQuery] GetLookupsVM model) =>
            Succeeded(await _lookups.GetLookupsAsync(model), "RequestSucceeded");

        [HttpGet]
        [Authorize(Permission.HrSettings.Manage)]
        public async Task<RequestResponse<List<LookupCategoryVM>>> GetCategories() =>
            Succeeded(await _lookups.GetCategoriesAsync(), "RequestSucceeded");

        [HttpPost]
        [Authorize(Permission.HrSettings.Manage)]
        public async Task<RequestResponse> AddLookup(AddLookupVM model)
        {
            var id = await _lookups.AddLookupAsync(model);
            return new RequestResponse(isDone: true) { Message = _localizer["LookupAdded"], OutId = id };
        }

        [HttpPost]
        [Authorize(Permission.HrSettings.Manage)]
        public async Task<RequestResponse> EditLookup(EditLookupVM model)
        {
            await _lookups.EditLookupAsync(model);
            return Succeeded("LookupEdited");
        }

        [HttpPost]
        [Authorize(Permission.HrSettings.Manage)]
        public async Task<RequestResponse> SetActive(SetLookupActiveVM model)
        {
            await _lookups.SetActiveAsync(model);
            return Succeeded(model.IsActive ? "LookupActivated" : "LookupDeactivated");
        }

        private RequestResponse<T> Succeeded<T>(T data, string messageKey) =>
            new() { IsDone = true, Message = _localizer[messageKey], Data = data };

        private RequestResponse Succeeded(string messageKey) =>
            new(isDone: true) { Message = _localizer[messageKey] };
    }
}
