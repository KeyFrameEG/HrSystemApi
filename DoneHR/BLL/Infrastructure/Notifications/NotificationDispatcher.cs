using System.Text.Json;
using BLL.Infrastructure.Settings;
using BLL.ViewModels.Notifications;
using DAL.Seeder;
using DAL;
using DAL.Entities.Notifications;
using Helper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BLL.Infrastructure.Notifications
{
    /// <param name="Type">A type registered in NotificationTypes.</param>
    /// <param name="UserIds">Everyone the event concerns; the dispatcher removes the actor, repeats, inactive users, and users who switched the group off.</param>
    /// <param name="Params">The values of the text's placeholders; never a salary, a medical reason, or a sensitive file name.</param>
    public sealed record NotificationRequest(
        string Type,
        IReadOnlyCollection<string> UserIds,
        IReadOnlyDictionary<string, string> Params,
        NotificationTarget? Target = null);

    /// <summary>The record the notification opens; the frontend checks access again when it opens it.</summary>
    public sealed record NotificationTarget(string EntityType, int EntityId);

    /// <summary>
    /// Sends to the user's open connections (SignalR, in the API). Best effort: it never throws, because
    /// the notification is already stored and the bell shows it on the next load.
    /// </summary>
    public interface INotificationPusher
    {
        Task PushAsync(string userId, NotificationVM notification);

        Task PushReadAsync(string userId, int unreadCount);
    }

    /// <summary>
    /// The one way a part raises a notification (pattern of Done's NotificationDispatcher). Call it after
    /// the action is saved and its transaction committed.
    /// </summary>
    public interface INotificationDispatcher : IScopedService
    {
        Task NotifyAsync(NotificationRequest request);
    }

    /// <summary>
    /// Stores one notification per recipient and pushes it in the recipient's language. It uses its own
    /// context, so changes the caller has not saved are never saved from here. A failure after the type
    /// check is logged and swallowed: the action that raised the notification is already saved, and
    /// failing its request would make the user repeat it.
    /// </summary>
    public class NotificationDispatcher : INotificationDispatcher
    {
        private readonly DbContextOptions<Context> _options;
        private readonly ICurrentUser _currentUser;
        private readonly INotificationPusher _pusher;
        private readonly IHrSettings _settings;
        private readonly ILogger<NotificationDispatcher> _logger;

        public NotificationDispatcher(DbContextOptions<Context> options, ICurrentUser currentUser, INotificationPusher pusher, IHrSettings settings,
            ILogger<NotificationDispatcher> logger)
        {
            _options = options;
            _currentUser = currentUser;
            _pusher = pusher;
            _settings = settings;
            _logger = logger;
        }

        public async Task NotifyAsync(NotificationRequest request)
        {
            var group = NotificationTypes.GroupOf(request.Type);
            try
            {
                await using var context = new Context(_options, _currentUser);
                var recipients = await RecipientsAsync(context, request, group);
                if (recipients.Count == 0)
                    return;

                var rows = recipients.Select(recipient => NewNotification(request, recipient.Id)).ToList();
                context.Notifications.AddRange(rows);
                await context.SaveChangesAsync();
                await PushAllAsync(context, rows, recipients);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Notification {Type} was not delivered.", request.Type);
            }
        }

        private sealed record Recipient(string Id, string PreferredLanguage);

        /// <summary>The active users of the request, without the actor, each once, minus those who switched an optional group off.</summary>
        private async Task<List<Recipient>> RecipientsAsync(Context context, NotificationRequest request, NotificationGroup group)
        {
            var actorId = _currentUser.UserId;
            var userIds = request.UserIds.Where(id => id != actorId).Distinct().ToList();
            var mandatory = (await _settings.GetListAsync(SettingKeys.MandatoryNotificationGroups)).Contains(group.Key);
            var switchedOff = mandatory
                ? []
                : await context.NotificationSettings
                    .Where(s => s.Group == group.Key && !s.IsEnabled && userIds.Contains(s.UserId))
                    .Select(s => s.UserId)
                    .ToListAsync();

            return await context.Users
                .Where(u => userIds.Contains(u.Id) && u.IsActive && !switchedOff.Contains(u.Id))
                .Select(u => new Recipient(u.Id, u.PreferredLanguage))
                .ToListAsync();
        }

        private static Notification NewNotification(NotificationRequest request, string userId) => new()
        {
            UserId = userId,
            Type = request.Type,
            Params = JsonSerializer.Serialize(request.Params),
            EntityType = request.Target?.EntityType,
            EntityId = request.Target?.EntityId,
        };

        private async Task PushAllAsync(Context context, List<Notification> rows, List<Recipient> recipients)
        {
            var actor = await context.Users
                .Where(u => u.Id == _currentUser.UserId)
                .Select(u => new { u.NameAr, u.NameEn })
                .FirstOrDefaultAsync();
            var languageByUser = recipients.ToDictionary(r => r.Id, r => r.PreferredLanguage);

            foreach (var row in rows)
            {
                var culture = NotificationTexts.CultureOf(languageByUser[row.UserId]);
                var actorName = actor == null ? null : culture.TwoLetterISOLanguageName == "en" ? actor.NameEn : actor.NameAr;
                await _pusher.PushAsync(row.UserId, NotificationMapping.ToVM(row, actorName, culture));
            }
        }
    }
}
