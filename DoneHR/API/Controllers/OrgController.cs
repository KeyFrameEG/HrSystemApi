using API.Filters;
using BLL.Services;
using BLL.ViewModels.Organization;
using Helper;
using Helper.Auth;
using Helper.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace API.Controllers
{
    /// <summary>The organization structure: any signed-in user reads it (dropdowns, letters); HR with HrOrg.Manage changes it.</summary>
    [ApiController]
    [Phase(2)]
    [Route("api/[controller]/[action]")]
    public class OrgController : ControllerBase
    {
        private readonly IOrgService _org;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public OrgController(IOrgService org, IStringLocalizer<SharedResource> localizer)
        {
            _org = org;
            _localizer = localizer;
        }

        [HttpGet]
        public async Task<RequestResponse<List<CompanyListItemVM>>> GetCompanies([FromQuery] GetCompaniesVM model) =>
            Succeeded(await _org.GetCompaniesAsync(model), "RequestSucceeded");

        [HttpGet]
        public async Task<RequestResponse<CompanyVM>> GetCompany([FromQuery] GetCompanyVM model) =>
            Succeeded(await _org.GetCompanyAsync(model), "RequestSucceeded");

        [HttpPost]
        [Authorize(Permission.HrOrg.Manage)]
        public async Task<RequestResponse> AddCompany([FromForm] AddCompanyVM model)
        {
            var id = await _org.AddCompanyAsync(model);
            return new RequestResponse(isDone: true) { Message = _localizer["CompanyAdded"], OutId = id };
        }

        [HttpPost]
        [Authorize(Permission.HrOrg.Manage)]
        public async Task<RequestResponse> EditCompany([FromForm] EditCompanyVM model)
        {
            await _org.EditCompanyAsync(model);
            return Succeeded("CompanyEdited");
        }

        [HttpPost]
        [Authorize(Permission.HrOrg.Manage)]
        public async Task<RequestResponse> SetCompanyActive(SetCompanyActiveVM model)
        {
            await _org.SetCompanyActiveAsync(model);
            return Succeeded(model.IsActive ? "CompanyActivated" : "CompanyDeactivated");
        }

        [HttpGet]
        public async Task<RequestResponse<CompanyImpactVM>> GetCompanyImpact([FromQuery] GetCompanyVM model) =>
            Succeeded(await _org.GetCompanyImpactAsync(model), "RequestSucceeded");

        [HttpGet]
        public async Task<RequestResponse<List<SectorVM>>> GetSectors([FromQuery] GetSectorsVM model) =>
            Succeeded(await _org.GetSectorsAsync(model), "RequestSucceeded");

        [HttpPost]
        [Authorize(Permission.HrOrg.Manage)]
        public async Task<RequestResponse> AddSector(AddSectorVM model)
        {
            var id = await _org.AddSectorAsync(model);
            return new RequestResponse(isDone: true) { Message = _localizer["SectorAdded"], OutId = id };
        }

        [HttpPost]
        [Authorize(Permission.HrOrg.Manage)]
        public async Task<RequestResponse> EditSector(EditSectorVM model)
        {
            await _org.EditSectorAsync(model);
            return Succeeded("SectorEdited");
        }

        [HttpPost]
        [Authorize(Permission.HrOrg.Manage)]
        public async Task<RequestResponse> SetSectorActive(SetSectorActiveVM model)
        {
            await _org.SetSectorActiveAsync(model);
            return Succeeded(model.IsActive ? "SectorActivated" : "SectorDeactivated");
        }

        private RequestResponse<T> Succeeded<T>(T data, string messageKey) =>
            new() { IsDone = true, Message = _localizer[messageKey], Data = data };

        private RequestResponse Succeeded(string messageKey) =>
            new(isDone: true) { Message = _localizer[messageKey] };
    }
}
