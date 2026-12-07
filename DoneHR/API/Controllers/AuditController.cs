using BLL.Services;
using BLL.ViewModels.Audit;
using Helper;
using Helper.Auth;
using Helper.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace API.Controllers
{
    [ApiController]
    [Authorize(Permission.HrAudit.View)]
    [Route("api/[controller]/[action]")]
    public class AuditController : ControllerBase
    {
        private readonly IAuditService _audit;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public AuditController(IAuditService audit, IStringLocalizer<SharedResource> localizer)
        {
            _audit = audit;
            _localizer = localizer;
        }

        [HttpPost]
        public async Task<RequestResponse<List<AuditLogVM>>> GetAuditLog(GetAuditLogVM model)
        {
            var (entries, totalCount) = await _audit.GetAuditLogAsync(model);
            return Page(entries, totalCount);
        }

        [HttpPost]
        public async Task<RequestResponse<List<SensitiveViewVM>>> GetSensitiveViews(GetSensitiveViewsVM model)
        {
            var (views, totalCount) = await _audit.GetSensitiveViewsAsync(model);
            return Page(views, totalCount);
        }

        private RequestResponse<List<T>> Page<T>(List<T> rows, int totalCount) =>
            new() { IsDone = true, Message = _localizer["RequestSucceeded"], Data = rows, TotalCount = totalCount };
    }
}
