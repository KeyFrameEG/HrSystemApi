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
        private readonly IDepartmentsService _departments;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public OrgController(IOrgService org, IDepartmentsService departments, IStringLocalizer<SharedResource> localizer)
        {
            _org = org;
            _departments = departments;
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

        [HttpGet]
        public async Task<RequestResponse<SectorImpactVM>> GetSectorImpact([FromQuery] GetImpactVM model) =>
            Succeeded(await _org.GetSectorImpactAsync(model), "RequestSucceeded");

        [HttpGet]
        public async Task<RequestResponse<List<DepartmentVM>>> GetDepartments([FromQuery] GetDepartmentsVM model) =>
            Succeeded(await _departments.GetDepartmentsAsync(model), "RequestSucceeded");

        [HttpGet]
        public async Task<RequestResponse<List<SectorTreeVM>>> GetDepartmentTree([FromQuery] GetDepartmentTreeVM model) =>
            Succeeded(await _departments.GetDepartmentTreeAsync(model), "RequestSucceeded");

        [HttpPost]
        [Authorize(Permission.HrOrg.Manage)]
        public async Task<RequestResponse> AddDepartment(AddDepartmentVM model)
        {
            var id = await _departments.AddDepartmentAsync(model);
            return new RequestResponse(isDone: true) { Message = _localizer["DepartmentAdded"], OutId = id };
        }

        [HttpPost]
        [Authorize(Permission.HrOrg.Manage)]
        public async Task<RequestResponse> EditDepartment(EditDepartmentVM model)
        {
            await _departments.EditDepartmentAsync(model);
            return Succeeded("DepartmentEdited");
        }

        [HttpPost]
        [Authorize(Permission.HrOrg.Manage)]
        public async Task<RequestResponse> SetDepartmentActive(SetDepartmentActiveVM model)
        {
            await _departments.SetDepartmentActiveAsync(model);
            return Succeeded(model.IsActive ? "DepartmentActivated" : "DepartmentDeactivated");
        }

        [HttpGet]
        public async Task<RequestResponse<DepartmentImpactVM>> GetDepartmentImpact([FromQuery] GetImpactVM model) =>
            Succeeded(await _departments.GetDepartmentImpactAsync(model), "RequestSucceeded");

        [HttpGet]
        public async Task<RequestResponse<List<CostCenterVM>>> GetCostCenters([FromQuery] GetCostCentersVM model) =>
            Succeeded(await _departments.GetCostCentersAsync(model), "RequestSucceeded");

        [HttpPost]
        [Authorize(Permission.HrOrg.Manage)]
        public async Task<RequestResponse> SaveCostCenter(SaveCostCenterVM model)
        {
            var id = await _departments.SaveCostCenterAsync(model);
            return new RequestResponse(isDone: true) { Message = _localizer[model.Id == 0 ? "CostCenterAdded" : "CostCenterEdited"], OutId = id };
        }

        private RequestResponse<T> Succeeded<T>(T data, string messageKey) =>
            new() { IsDone = true, Message = _localizer[messageKey], Data = data };

        private RequestResponse Succeeded(string messageKey) =>
            new(isDone: true) { Message = _localizer[messageKey] };
    }
}
