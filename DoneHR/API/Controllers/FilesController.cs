using API.Services.Files;
using BLL.ViewModels.Files;
using Helper;
using Helper.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Net.Http.Headers;

namespace API.Controllers
{
    /// <summary>
    /// Private files: SignUrls gives a short-lived URL for each file the user may open, and Open serves
    /// the file for a valid URL without a token, so img tags and download links work.
    /// </summary>
    [ApiController]
    [Route("api/[controller]/[action]")]
    public class FilesController : ControllerBase
    {
        private readonly PrivateFiles _files;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public FilesController(PrivateFiles files, IStringLocalizer<SharedResource> localizer)
        {
            _files = files;
            _localizer = localizer;
        }

        [HttpPost]
        public async Task<RequestResponse<List<SignedUrlVM>>> SignUrls(SignUrlsVM model) => new()
        {
            IsDone = true,
            Message = _localizer["RequestSucceeded"],
            Data = await _files.SignUrlsAsync(User, model.Names, Url.Action(nameof(Open), null, null, Request.Scheme)!),
        };

        /// <summary>
        /// Shown inline (images, PDF) under its original name. The type is the one checked at upload, and
        /// nosniff stops the browser from guessing another one.
        /// </summary>
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Open([FromQuery] OpenFileVM model)
        {
            var file = await _files.OpenAsync(model);
            Response.Headers.CacheControl = "private, no-store";
            Response.Headers.XContentTypeOptions = "nosniff";
            Response.Headers.ContentDisposition = new ContentDispositionHeaderValue("inline") { FileNameStar = file.OriginalName }.ToString();
            return PhysicalFile(file.Path, file.ContentType, enableRangeProcessing: true);
        }
    }
}
