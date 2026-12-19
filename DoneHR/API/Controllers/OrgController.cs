using API.Filters;
using API.Services;
using BLL.Services;
using BLL.ViewModels.Organization;
using Helper;
using Helper.Auth;
using Helper.Exceptions;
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
        private readonly IPositionsService _positions;
        private readonly ILocationsService _locations;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public OrgController(
            IOrgService org,
            IDepartmentsService departments,
            IPositionsService positions,
            ILocationsService locations,
            IStringLocalizer<SharedResource> localizer)
        {
            _org = org;
            _departments = departments;
            _positions = positions;
            _locations = locations;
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

        [HttpGet]
        public async Task<RequestResponse<List<PositionVM>>> GetPositions([FromQuery] GetPositionsVM model) =>
            Succeeded(await _positions.GetPositionsAsync(model), "RequestSucceeded");

        [HttpPost]
        [Authorize(Permission.HrOrg.Manage)]
        public async Task<RequestResponse> AddPosition(AddPositionVM model)
        {
            var id = await _positions.AddPositionAsync(model);
            return new RequestResponse(isDone: true) { Message = _localizer["PositionAdded"], OutId = id };
        }

        [HttpPost]
        [Authorize(Permission.HrOrg.Manage)]
        public async Task<RequestResponse> EditPosition(EditPositionVM model)
        {
            var overHeadcount = await _positions.EditPositionAsync(model);
            return Succeeded(overHeadcount ? "PositionEditedOverHeadcount" : "PositionEdited");
        }

        [HttpPost]
        [Authorize(Permission.HrOrg.Manage)]
        public async Task<RequestResponse> SetPositionActive(SetPositionActiveVM model)
        {
            await _positions.SetPositionActiveAsync(model);
            return Succeeded(model.IsActive ? "PositionActivated" : "PositionDeactivated");
        }

        /// <summary>
        /// The roles for the position form's suggested role, without their permissions or users: whoever edits
        /// positions chooses one without needing HrRoles.Manage.
        /// </summary>
        [HttpGet]
        [Authorize(Permission.HrOrg.Manage)]
        public async Task<RequestResponse<List<RoleOptionVM>>> GetRoleOptions() =>
            Succeeded(await _positions.GetRoleOptionsAsync(), "RequestSucceeded");

        /// <summary>The salary bands are restricted data: only a user with HrPackage.View gets their amounts.</summary>
        [HttpGet]
        public async Task<RequestResponse<List<GradeVM>>> GetGrades([FromQuery] GetGradesVM model) =>
            Succeeded(await _positions.GetGradesAsync(model, User.HasAnyPermission(Permission.HrPackage.View)), "RequestSucceeded");

        /// <summary>Writing a band also needs HrPackage.View, so nobody sets amounts they are not allowed to see.</summary>
        [HttpPost]
        [Authorize(Permission.HrOrg.Manage)]
        public async Task<RequestResponse> SaveGrade(SaveGradeVM model)
        {
            if (!User.HasAnyPermission(Permission.HrPackage.View))
                throw new ForbiddenException();
            var id = await _positions.SaveGradeAsync(model);
            return new RequestResponse(isDone: true) { Message = _localizer[model.Id == 0 ? "GradeAdded" : "GradeEdited"], OutId = id };
        }

        [HttpGet]
        public async Task<RequestResponse<List<LocationVM>>> GetLocations([FromQuery] GetLocationsVM model) =>
            Succeeded(await _locations.GetLocationsAsync(model), "RequestSucceeded");

        [HttpPost]
        [Authorize(Permission.HrOrg.Manage)]
        public async Task<RequestResponse> AddLocation(AddLocationVM model)
        {
            var id = await _locations.AddLocationAsync(model);
            return new RequestResponse(isDone: true) { Message = _localizer["LocationAdded"], OutId = id };
        }

        [HttpPost]
        [Authorize(Permission.HrOrg.Manage)]
        public async Task<RequestResponse> EditLocation(EditLocationVM model)
        {
            await _locations.EditLocationAsync(model);
            return Succeeded("LocationEdited");
        }

        [HttpPost]
        [Authorize(Permission.HrOrg.Manage)]
        public async Task<RequestResponse> SetLocationActive(SetLocationActiveVM model)
        {
            await _locations.SetLocationActiveAsync(model);
            return Succeeded(model.IsActive ? "LocationActivated" : "LocationDeactivated");
        }

        [HttpGet]
        public async Task<RequestResponse<LocationImpactVM>> GetLocationImpact([FromQuery] GetLocationVM model) =>
            Succeeded(await _locations.GetLocationImpactAsync(model), "RequestSucceeded");

        private RequestResponse<T> Succeeded<T>(T data, string messageKey) =>
            new() { IsDone = true, Message = _localizer[messageKey], Data = data };

        private RequestResponse Succeeded(string messageKey) =>
            new(isDone: true) { Message = _localizer[messageKey] };
    }
}
