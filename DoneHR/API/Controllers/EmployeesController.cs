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
    /// <summary>Employee files. Creating one (screen ش03) and its drafts need HrEmployee.Add; deleting a draft needs HrEmployee.Delete.</summary>
    [ApiController]
    [Phase(3)]
    [Route("api/[controller]/[action]")]
    public class EmployeesController : ControllerBase
    {
        private readonly IHiringService _hiring;
        private readonly IEmployeeDraftsService _drafts;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public EmployeesController(IHiringService hiring, IEmployeeDraftsService drafts, IStringLocalizer<SharedResource> localizer)
        {
            _hiring = hiring;
            _drafts = drafts;
            _localizer = localizer;
        }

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
