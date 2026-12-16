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
    /// Employee files. The directory needs HrEmployee.List, HrEmployee.ViewAll, or people under the user by
    /// relationship; the org chart a signed-in user; the picker the permission of its purpose. The file opens
    /// within the scope, each section for who may read it; HrEmployee.Edit edits a section. Creating an
    /// employee (screen ش03) and its drafts need HrEmployee.Add; deleting a draft needs HrEmployee.Delete. The job
    /// history opens within the scope.
    /// </summary>
    [ApiController]
    [Phase(3)]
    [Route("api/[controller]/[action]")]
    public class EmployeesController : ControllerBase
    {
        private readonly IHiringService _hiring;
        private readonly IEmployeeDraftsService _drafts;
        private readonly IDirectoryService _directory;
        private readonly IEmployeeFileService _file;
        private readonly IEmployeeSectionsService _sections;
        private readonly IJobHistoryService _history;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public EmployeesController(
            IHiringService hiring,
            IEmployeeDraftsService drafts,
            IDirectoryService directory,
            IEmployeeFileService file,
            IEmployeeSectionsService sections,
            IJobHistoryService history,
            IStringLocalizer<SharedResource> localizer)
        {
            _hiring = hiring;
            _drafts = drafts;
            _directory = directory;
            _file = file;
            _sections = sections;
            _history = history;
            _localizer = localizer;
        }

        [HttpGet]
        [Authorize]
        public async Task<RequestResponse<EmployeeFileVM>> GetEmployeeById([FromQuery] EmployeeIdVM model) =>
            Succeeded(await _file.GetEmployeeByIdAsync(model.Id), "RequestSucceeded");

        [HttpGet]
        [Authorize]
        public async Task<RequestResponse<EmployeeSectionVM>> GetSection([FromQuery] GetSectionVM model) =>
            Succeeded(await _file.GetSectionAsync(model), "RequestSucceeded");

        [HttpPost]
        [Authorize(Permission.HrEmployee.Edit)]
        public async Task<RequestResponse> EditSection(EditSectionVM model)
        {
            await _sections.EditSectionAsync(model);
            return new RequestResponse(isDone: true) { Message = _localizer["SectionSaved"], OutId = model.EmployeeId };
        }

        [HttpPost]
        [Authorize(Permission.HrEmployee.Edit)]
        public async Task<RequestResponse> SetPhoto([FromForm] SetPhotoVM model)
        {
            await _file.SetPhotoAsync(model);
            return new RequestResponse(isDone: true) { Message = _localizer["PhotoSaved"], OutId = model.EmployeeId };
        }

        [HttpGet]
        [Authorize]
        public async Task<RequestResponse<MyDataExportVM>> ExportMyData() =>
            Succeeded(await _file.ExportMyDataAsync(), "RequestSucceeded");

        [HttpPost]
        [Authorize]
        public async Task<RequestResponse<List<JobHistoryItemVM>>> GetHistory(GetHistoryVM model) =>
            Succeeded(await _history.GetHistoryAsync(model), "RequestSucceeded");

        [HttpPost]
        [Authorize]
        public async Task<RequestResponse<List<EmployeeListItemVM>>> GetEmployees(GetEmployeesVM model)
        {
            var (employees, totalCount) = await _directory.GetEmployeesAsync(model);
            var response = Succeeded(employees, "RequestSucceeded");
            response.TotalCount = totalCount;
            return response;
        }

        [HttpPost]
        [Authorize]
        public async Task<RequestResponse<OrgChartVM>> GetOrgChart(GetOrgChartVM model) =>
            Succeeded(await _directory.GetOrgChartAsync(model), "RequestSucceeded");

        [HttpPost]
        [Authorize]
        public async Task<RequestResponse<List<EmployeePickerItemVM>>> GetEmployeePicker(GetEmployeePickerVM model) =>
            Succeeded(await _directory.GetEmployeePickerAsync(model), "RequestSucceeded");

        [HttpPost]
        [Authorize(Permission.HrEmployee.Add)]
        public async Task<RequestResponse<List<AccountOptionVM>>> GetAccountPicker(GetAccountPickerVM model) =>
            Succeeded(await _hiring.GetAccountPickerAsync(model), "RequestSucceeded");

        [HttpPost]
        [Authorize(Permission.HrEmployee.Add)]
        public async Task<RequestResponse<List<ManagerOptionVM>>> GetManagerPicker(GetManagerPickerVM model) =>
            Succeeded(await _hiring.GetManagerPickerAsync(model), "RequestSucceeded");

        [HttpPost]
        [Authorize(Permission.HrEmployee.Add)]
        public async Task<RequestResponse<PersonCheckVM>> CheckPerson(CheckPersonVM model) =>
            Succeeded(await _hiring.CheckPersonAsync(model), "RequestSucceeded");

        [HttpGet]
        [Authorize(Permission.HrEmployee.Add)]
        public async Task<RequestResponse<CreateOptionsVM>> GetCreateOptions() =>
            Succeeded(await _hiring.GetCreateOptionsAsync(), "RequestSucceeded");

        [HttpPost]
        [Authorize(Permission.HrEmployee.Add)]
        public async Task<RequestResponse<EmployeeCreatedVM>> CreateEmployee([FromForm] CreateEmployeeVM model)
        {
            var (employee, overHeadcount) = await _hiring.CreateEmployeeAsync(model);
            var response = Succeeded(employee, overHeadcount ? "EmployeeCreatedOverHeadcount" : "EmployeeCreated");
            response.OutId = employee.EmployeeId;
            return response;
        }

        [HttpGet]
        [Authorize(Permission.HrEmployee.Add)]
        public async Task<RequestResponse<List<DraftListItemVM>>> GetDrafts() =>
            Succeeded(await _drafts.GetDraftsAsync(), "RequestSucceeded");

        [HttpGet]
        [Authorize(Permission.HrEmployee.Add)]
        public async Task<RequestResponse<EmployeeDraftVM>> GetDraft([FromQuery] DraftIdVM model) =>
            Succeeded(await _drafts.GetDraftAsync(model), "RequestSucceeded");

        [HttpPost]
        [Authorize(Permission.HrEmployee.Add)]
        public async Task<RequestResponse> SaveDraft(SaveDraftVM model)
        {
            var id = await _drafts.SaveDraftAsync(model);
            return new RequestResponse(isDone: true) { Message = _localizer["DraftSaved"], OutId = id };
        }

        [HttpPost]
        [Authorize(Permission.HrEmployee.Delete)]
        public async Task<RequestResponse> DeleteDraft(DraftIdVM model)
        {
            await _drafts.DeleteDraftAsync(model);
            return new RequestResponse(isDone: true) { Message = _localizer["DraftDeleted"] };
        }

        private RequestResponse<T> Succeeded<T>(T data, string messageKey) =>
            new() { IsDone = true, Message = _localizer[messageKey], Data = data };
    }
}
