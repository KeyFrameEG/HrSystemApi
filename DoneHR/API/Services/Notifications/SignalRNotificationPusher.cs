using API.Hubs;
using BLL.Infrastructure.Notifications;
using BLL.ViewModels.Notifications;
using Microsoft.AspNetCore.SignalR;

namespace API.Services.Notifications
{
    /// <summary>
    /// Best effort: the notification is already stored, so a push that fails is logged and the user sees
    /// it in the bell on the next load.
    /// </summary>
    public class SignalRNotificationPusher : INotificationPusher
    {
        private readonly IHubContext<NotificationHub> _hub;
        private readonly ILogger<SignalRNotificationPusher> _logger;

        public SignalRNotificationPusher(IHubContext<NotificationHub> hub, ILogger<SignalRNotificationPusher> logger)
        {
            _hub = hub;
            _logger = logger;
        }

        public Task PushAsync(string userId, NotificationVM notification) =>
            SendAsync(userId, NotificationHub.ReceiveNotification, notification);

        /// <summary>Tells the user's other open tabs to refresh the bell's count.</summary>
        public Task PushReadAsync(string userId, int unreadCount) =>
            SendAsync(userId, NotificationHub.NotificationsRead, new { unreadCount });

        private async Task SendAsync(string userId, string method, object payload)
        {
            try
            {
                await _hub.Clients.User(userId).SendAsync(method, payload);
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "Push {Method} to a user failed.", method);
            }
        }
    }
}
