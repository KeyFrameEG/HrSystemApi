using BLL.ViewModels.Notifications;
using Helper;

namespace BLL.Services
{
    /// <summary>The signed-in user's own bell and notification settings.</summary>
    public interface INotificationsService : IScopedService
    {
        Task<(MyNotificationsVM Page, int TotalCount)> GetMyNotificationsAsync(GetMyNotificationsVM model);

        /// <summary>Returns the user's unread count after the change.</summary>
        Task<int> MarkReadAsync(MarkReadVM model);

        Task<List<NotificationSettingVM>> GetMySettingsAsync();
        Task SaveMySettingsAsync(SaveNotificationSettingsVM model);
    }
}
