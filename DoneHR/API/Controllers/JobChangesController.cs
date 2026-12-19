using API.Filters;
using BLL.Services;
using BLL.ViewModels.Employees;
using DAL.Entities.Employees;
using Helper;
using Helper.Auth;
using Helper.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace API.Controllers
{
    /// <summary>Job changes (screen ش05): HrEmployee.JobChange, on employees in the user's scope.</summary>
    [ApiController]
    [Phase(3)]
    [Route("api/[controller]/[action]")]
    public class JobChangesController : ControllerBase
    {
        private readonly IJobChangeService _jobChanges;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public JobChangesController(IJobChangeService jobChanges, IStringLocalizer<SharedResource> localizer)
        {
            _jobChanges = jobChanges;
            _localizer = localizer;
        }

        [HttpPost]
        [Authorize(Permission.HrEmployee.JobChange)]
        public async Task<RequestResponse<JobChangePreviewVM>> Preview(JobChangeVM model) =>
            new() { IsDone = true, Message = _localizer["RequestSucceeded"], Data = await _jobChanges.PreviewAsync(model) };

        [HttpPost]
        [Authorize(Permission.HrEmployee.JobChange)]
        public async Task<RequestResponse<JobChangeSavedVM>> Save(JobChangeVM model)
        {
            var saved = await _jobChanges.SaveAsync(model);
            var messageKey = saved.Status == nameof(JobChangeStatus.Scheduled) ? "JobChangeScheduled" : "JobChangeApplied";
            return new() { IsDone = true, Message = _localizer[messageKey], Data = saved, OutId = saved.Id };
        }

        [HttpGet]
        [Authorize(Permission.HrEmployee.JobChange)]
        public async Task<RequestResponse<List<ScheduledJobChangeVM>>> GetScheduled([FromQuery] GetScheduledChangesVM model) =>
            new() { IsDone = true, Message = _localizer["RequestSucceeded"], Data = await _jobChanges.GetScheduledAsync(model) };

        [HttpPost]
        [Authorize(Permission.HrEmployee.JobChange)]
        public async Task<RequestResponse> Cancel(JobChangeIdVM model)
        {
            await _jobChanges.CancelAsync(model);
            return new RequestResponse(isDone: true) { Message = _localizer["JobChangeCancelled"], OutId = model.Id };
        }
    }
}
