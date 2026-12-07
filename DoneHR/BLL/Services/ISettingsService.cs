using BLL.ViewModels.Settings;
using Helper;

namespace BLL.Services
{
    /// <summary>The settings screen (ش26): read a section, preview a save, save, and the phases for the menu.</summary>
    public interface ISettingsService : IScopedService
    {
        Task<List<SettingVM>> GetSettingsAsync(GetSettingsVM model);
        Task<List<SettingChangeVM>> PreviewChangesAsync(SaveSettingsVM model);
        Task<List<SettingChangeVM>> SaveSettingsAsync(SaveSettingsVM model);
        Task<List<FeatureVM>> GetEnabledFeaturesAsync();
        Task<List<CountryVM>> GetCountriesAsync();
    }
}
