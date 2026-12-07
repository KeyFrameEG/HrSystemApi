using BLL.Services;
using BLL.ViewModels.Settings;
using Helper;
using Helper.Auth;
using Helper.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace API.Controllers
{
    /// <summary>The system and country settings (ش26): HrSettings.Manage; the enabled phases for the menu: any signed-in user.</summary>
    [ApiController]
    [Route("api/[controller]/[action]")]
    public class SettingsController : ControllerBase
    {
        private readonly ISettingsService _settings;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public SettingsController(ISettingsService settings, IStringLocalizer<SharedResource> localizer)
        {
            _settings = settings;
            _localizer = localizer;
        }

        [HttpGet]
        [Authorize(Permission.HrSettings.Manage)]
        public async Task<RequestResponse<List<SettingVM>>> GetSettings([FromQuery] GetSettingsVM model) =>
            Succeeded(await _settings.GetSettingsAsync(model), "RequestSucceeded");

        /// <summary>The changes a save would make, to confirm; nothing is saved.</summary>
        [HttpPost]
        [Authorize(Permission.HrSettings.Manage)]
        public async Task<RequestResponse<List<SettingChangeVM>>> PreviewChanges(SaveSettingsVM model) =>
            Succeeded(await _settings.PreviewChangesAsync(model), "RequestSucceeded");

        [HttpPost]
        [Authorize(Permission.HrSettings.Manage)]
        public async Task<RequestResponse<List<SettingChangeVM>>> SaveSettings(SaveSettingsVM model)
        {
            var changes = await _settings.SaveSettingsAsync(model);
            return Succeeded(changes, changes.Count == 0 ? "SettingsNoChanges" : "SettingsSaved");
        }

        /// <summary>The supported countries with their country settings in force (tab "الشركات والدول").</summary>
        [HttpGet]
        [Authorize(Permission.HrSettings.Manage)]
        public async Task<RequestResponse<List<CountryVM>>> GetCountries() =>
            Succeeded(await _settings.GetCountriesAsync(), "RequestSucceeded");

        [HttpGet]
        public async Task<RequestResponse<List<FeatureVM>>> GetEnabledFeatures() =>
            Succeeded(await _settings.GetEnabledFeaturesAsync(), "RequestSucceeded");

        private RequestResponse<T> Succeeded<T>(T data, string messageKey) =>
            new() { IsDone = true, Message = _localizer[messageKey], Data = data };
    }
}
