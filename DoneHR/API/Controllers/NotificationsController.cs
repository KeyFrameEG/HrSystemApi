using BLL.Services;
using BLL.ViewModels.Notifications;
using Helper;
using Helper.Resources;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace API.Controllers
{
    /// <summary>The signed-in user's bell and notification settings; any signed-in user, their own rows only.</summary>
    [ApiController]
    [Route("api/[controller]/[action]")]
    public class NotificationsController : ControllerBase
    {
        private readonly INotificationsService _notifications;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public NotificationsController(INotificationsService notifications, IStringLocalizer<SharedResource> localizer)
        {
            _notifications = notifications;
            _localizer = localizer;
        }

        [HttpPost]
        public async Task<RequestResponse<MyNotificationsVM>> GetMyNotifications(GetMyNotificationsVM model)
        {
            var (page, totalCount) = await _notifications.GetMyNotificationsAsync(model);
            var response = Succeeded(page, "RequestSucceeded");
            response.TotalCount = totalCount;
            return response;
        }

        /// <summary>The unread count after the change is in outId.</summary>
        [HttpPost]
        public async Task<RequestResponse> MarkRead(MarkReadVM model)
        {
            var unreadCount = await _notifications.MarkReadAsync(model);
            return new RequestResponse(isDone: true) { Message = _localizer["NotificationsMarkedRead"], OutId = unreadCount };
        }

        [HttpGet]
        public async Task<RequestResponse<List<NotificationSettingVM>>> GetMySettings() =>
            Succeeded(await _notifications.GetMySettingsAsync(), "RequestSucceeded");

        [HttpPost]
        public async Task<RequestResponse> SaveMySettings(SaveNotificationSettingsVM model)
        {
            await _notifications.SaveMySettingsAsync(model);
            return new RequestResponse(isDone: true) { Message = _localizer["NotificationSettingsSaved"] };
        }

        private RequestResponse<T> Succeeded<T>(T data, string messageKey) =>
            new() { IsDone = true, Message = _localizer[messageKey], Data = data };
    }
}
