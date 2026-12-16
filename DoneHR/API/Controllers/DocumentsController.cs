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
    /// <summary>Employee documents (screen ش09): HrDocument.List within the user's scope, an employee's own documents, and HrDocument.Manage to add or renew.</summary>
    [ApiController]
    [Phase(3)]
    [Route("api/[controller]/[action]")]
    public class DocumentsController : ControllerBase
    {
        private readonly IDocumentsService _documents;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public DocumentsController(IDocumentsService documents, IStringLocalizer<SharedResource> localizer)
        {
            _documents = documents;
            _localizer = localizer;
        }

        [HttpPost]
        [Authorize]
        public async Task<RequestResponse<DocumentsPageVM>> GetDocuments(GetDocumentsVM model)
        {
            var (page, totalCount) = await _documents.GetDocumentsAsync(model);
            return new() { IsDone = true, Message = _localizer["RequestSucceeded"], Data = page, TotalCount = totalCount };
        }

        [HttpPost]
        [Authorize(Permission.HrDocument.List)]
        public async Task<RequestResponse<List<DocumentVM>>> GetExpiring(GetExpiringVM model) =>
            new() { IsDone = true, Message = _localizer["RequestSucceeded"], Data = await _documents.GetExpiringAsync(model) };

        [HttpPost]
        [Authorize(Permission.HrDocument.Manage)]
        public async Task<RequestResponse<DocumentVM>> AddDocument([FromForm] AddDocumentVM model)
        {
            var document = await _documents.AddDocumentAsync(model);
            return new() { IsDone = true, Message = _localizer["DocumentAdded"], Data = document, OutId = document.Id };
        }

        [HttpPost]
        [Authorize(Permission.HrDocument.Manage)]
        public async Task<RequestResponse<DocumentVM>> ReplaceDocument([FromForm] ReplaceDocumentVM model)
        {
            var document = await _documents.ReplaceDocumentAsync(model);
            return new() { IsDone = true, Message = _localizer["DocumentReplaced"], Data = document, OutId = document.Id };
        }
    }
}
