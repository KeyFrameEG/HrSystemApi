using System.Globalization;
using System.Text.Json;
using BLL.ViewModels.Notifications;
using DAL.Entities.Notifications;

namespace BLL.Infrastructure.Notifications
{
    /// <summary>
    /// The same shape for the bell's list and for a push. CreatedAt is UTC without an offset, like every
    /// time the API returns, whether it was just saved (a push) or read back (the list).
    /// </summary>
    public static class NotificationMapping
    {
        public static NotificationVM ToVM(Notification notification, string? actorName, CultureInfo culture)
        {
            var parameters = JsonSerializer.Deserialize<Dictionary<string, string>>(notification.Params) ?? [];
            return new NotificationVM
            {
                Id = notification.Id,
                Type = notification.Type,
                Text = NotificationTexts.Render(notification.Type, parameters, actorName, culture),
                Params = parameters,
                EntityType = notification.EntityType,
                EntityId = notification.EntityId,
                ActorName = actorName,
                IsRead = notification.IsRead,
                CreatedAt = DateTime.SpecifyKind(notification.CreatedAt, DateTimeKind.Unspecified),
            };
        }
    }
}
