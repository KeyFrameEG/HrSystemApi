using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace API.Hubs
{
    /// <summary>
    /// Signed-in users only (the access token, sent as ?access_token= by the SignalR client). The server
    /// sends to a user by the user id in their token, so a connection receives only its own user's
    /// notifications; clients call nothing on it.
    /// </summary>
    [Authorize]
    public class NotificationHub : Hub
    {
        public const string Path = "/hubs/notifications";
        public const string ReceiveNotification = "ReceiveNotification";
        public const string NotificationsRead = "NotificationsRead";
    }
}
