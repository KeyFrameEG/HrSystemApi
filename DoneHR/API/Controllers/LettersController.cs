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
    /// <summary>Letters (screen ش08): templates for HrSettings.Manage, preview and issue for HrLetter.Issue.</summary>
    [ApiController]
    [Phase(3)]
    [Route("api/[controller]/[action]")]
    public class LettersController : ControllerBase
    {
        private readonly ILettersService _letters;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public LettersController(ILettersService letters, IStringLocalizer<SharedResource> localizer)
        {
            _letters = letters;
            _localizer = localizer;
        }

        [HttpGet]
        [Authorize]
        public async Task<RequestResponse<LetterTemplatesVM>> GetTemplates() =>
            new() { IsDone = true, Message = _localizer["RequestSucceeded"], Data = await _letters.GetTemplatesAsync() };

        [HttpPost]
        [Authorize(Permission.HrSettings.Manage)]
        public async Task<RequestResponse<LetterTemplateVM>> SaveTemplate(SaveLetterTemplateVM model)
        {
            var template = await _letters.SaveTemplateAsync(model);
            return new() { IsDone = true, Message = _localizer["LetterTemplateSaved"], Data = template, OutId = template.Id };
        }

        [HttpPost]
        [Authorize(Permission.HrLetter.Issue)]
        public async Task<RequestResponse<LetterPreviewVM>> Preview(LetterRequestVM model) =>
            new() { IsDone = true, Message = _localizer["RequestSucceeded"], Data = await _letters.PreviewAsync(model) };

        [HttpPost]
        [Authorize(Permission.HrLetter.Issue)]
        public async Task<RequestResponse<IssuedLetterVM>> Issue([FromForm] IssueLetterVM model)
        {
            var letter = await _letters.IssueAsync(model);
            return new() { IsDone = true, Message = _localizer["LetterIssued"], Data = letter, OutId = letter.Id };
        }
    }
}
