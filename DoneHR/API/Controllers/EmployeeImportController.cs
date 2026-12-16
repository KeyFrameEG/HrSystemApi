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
    /// <summary>Importing employees from Excel (screen ش02): HrEmployee.Import, on the user's own batches.</summary>
    [ApiController]
    [Phase(3)]
    [Route("api/[controller]/[action]")]
    public class EmployeeImportController : ControllerBase
    {
        private readonly IEmployeeImportService _import;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public EmployeeImportController(IEmployeeImportService import, IStringLocalizer<SharedResource> localizer)
        {
            _import = import;
            _localizer = localizer;
        }

        [HttpPost]
        [Authorize(Permission.HrEmployee.Import)]
        public async Task<RequestResponse<ImportUploadedVM>> Upload([FromForm] UploadImportVM model)
        {
            var uploaded = await _import.UploadAsync(model);
            return new() { IsDone = true, Message = _localizer["ImportUploaded"], Data = uploaded, OutId = uploaded.BatchId };
        }

        [HttpPost]
        [Authorize(Permission.HrEmployee.Import)]
        public async Task<RequestResponse<ImportMappedVM>> MapColumns(MapImportColumnsVM model) =>
            new() { IsDone = true, Message = _localizer["ImportMapped"], Data = await _import.MapColumnsAsync(model), OutId = model.BatchId };

        [HttpPost]
        [Authorize(Permission.HrEmployee.Import)]
        public async Task<RequestResponse<ImportReportVM>> Validate(ImportBatchIdVM model) =>
            new() { IsDone = true, Message = _localizer["ImportValidated"], Data = await _import.ValidateAsync(model), OutId = model.BatchId };

        [HttpPost]
        [Authorize(Permission.HrEmployee.Import)]
        public async Task<RequestResponse<ImportReportVM>> Commit(ImportBatchIdVM model) =>
            new() { IsDone = true, Message = _localizer["ImportCommitted"], Data = await _import.CommitAsync(model), OutId = model.BatchId };

        [HttpGet]
        [Authorize(Permission.HrEmployee.Import)]
        public async Task<RequestResponse<ImportReportVM>> GetErrors([FromQuery] ImportBatchIdVM model) =>
            new() { IsDone = true, Message = _localizer["RequestSucceeded"], Data = await _import.GetErrorsAsync(model), OutId = model.BatchId };
    }
}
