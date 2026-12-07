using Helper;
using Helper.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace API.Controllers
{
    /// <summary>Proves the API is running; open without a token.</summary>
    [ApiController]
    [AllowAnonymous]
    [Route("api/Health")]
    public class HealthController : ControllerBase
    {
        private readonly IStringLocalizer<SharedResource> _localizer;

        public HealthController(IStringLocalizer<SharedResource> localizer)
        {
            _localizer = localizer;
        }

        [HttpGet]
        public RequestResponse Get() => new(isDone: true) { Message = _localizer["HealthOk"] };
    }
}
