using System.Globalization;
using BLL.Infrastructure.Notifications;
using BLL.Infrastructure.Persistence;
using BLL.Infrastructure.Settings;
using BLL.MangmentOpreation;
using BLL.Services;
using BLL.ViewModels.Notifications;
using DAL.Entities.Notifications;
using DAL.Seeder;
using Helper;
using Helper.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BLL.Business
{
    /// <summary>
    /// Every query is limited to the signed-in user's own rows, so nobody reads or marks another user's
    /// notifications. A group HR made mandatory cannot be switched off.
    /// </summary>
    public class BLL_NotificationsService : INotificationsService
    {
        private readonly IUnitOfWork _uow;
        private readonly ICurrentUser _currentUser;
        private readonly INotificationPusher _pusher;
        private readonly IHrSettings _settings;

        public BLL_NotificationsService(IUnitOfWork uow, ICurrentUser currentUser, INotificationPusher pusher, IHrSettings settings)
        {
            _uow = uow;
            _currentUser = currentUser;
            _pusher = pusher;
            _settings = settings;
        }

        private string UserId => _currentUser.UserId ?? throw new NotAuthenticatedException();

        private IQueryable<Notification> MyNotifications => _uow.DbContext.Notifications.Where(n => n.UserId == UserId);

        public async Task<(MyNotificationsVM Page, int TotalCount)> GetMyNotificationsAsync(GetMyNotificationsVM model)
        {
            var listed = model.UnreadOnly ? MyNotifications.Where(n => !n.IsRead) : MyNotifications;
            var totalCount = await listed.CountAsync();
            var rows = await listed
                .OrderByDescending(n => n.Id)
                .Skip((model.PageNumber - 1) * model.PageSize)
                .Take(model.PageSize)
                .Select(n => new
                {
                    Notification = n,
                    Actor = _uow.DbContext.Users.Where(u => u.Id == n.CreatedBy).Select(u => new { u.NameAr, u.NameEn }).FirstOrDefault(),
                })
                .ToListAsync();

            var culture = CultureInfo.CurrentUICulture;
            var english = culture.TwoLetterISOLanguageName == "en";
            var page = new MyNotificationsVM
            {
                Notifications = rows
                    .Select(row => NotificationMapping.ToVM(row.Notification, english ? row.Actor?.NameEn : row.Actor?.NameAr, culture))
                    .ToList(),
                UnreadCount = await MyNotifications.CountAsync(n => !n.IsRead),
            };
            return (page, totalCount);
        }

        public async Task<int> MarkReadAsync(MarkReadVM model)
        {
            var userId = UserId;
            var now = DateTime.UtcNow;
            var toMark = MyNotifications.Where(n => !n.IsRead);
            if (!model.All)
                toMark = toMark.Where(n => model.Ids!.Contains(n.Id));

            var marked = await toMark.ExecuteUpdateAsync(set => set
                .SetProperty(n => n.IsRead, true)
                .SetProperty(n => n.ReadAt, now)
                .SetProperty(n => n.UpdatedAt, now)
                .SetProperty(n => n.UpdatedBy, userId));

            var unreadCount = await MyNotifications.CountAsync(n => !n.IsRead);
            if (marked > 0)
                await _pusher.PushReadAsync(userId, unreadCount);
            return unreadCount;
        }

        public async Task<List<NotificationSettingVM>> GetMySettingsAsync()
        {
            var userId = UserId;
            var saved = await _uow.DbContext.NotificationSettings
                .Where(s => s.UserId == userId)
                .ToDictionaryAsync(s => s.Group, s => s.IsEnabled);

            var mandatory = await _settings.GetListAsync(SettingKeys.MandatoryNotificationGroups);
            var culture = CultureInfo.CurrentUICulture;
            return NotificationGroups.All
                .Select(group => new NotificationSettingVM
                {
                    Group = group.Key,
                    Name = NotificationTexts.GroupName(group, culture),
                    IsEnabled = mandatory.Contains(group.Key) || saved.GetValueOrDefault(group.Key, true),
                    IsMandatory = mandatory.Contains(group.Key),
                })
                .ToList();
        }

        /// <summary>The last choice of a group wins when it is sent twice.</summary>
        public async Task SaveMySettingsAsync(SaveNotificationSettingsVM model)
        {
            var userId = UserId;
            var choices = model.Settings
                .GroupBy(choice => NotificationGroups.Find(choice.Group)!)
                .ToDictionary(g => g.Key, g => g.Last().IsEnabled);
            var mandatory = await _settings.GetListAsync(SettingKeys.MandatoryNotificationGroups);
            if (choices.Any(choice => mandatory.Contains(choice.Key.Key) && !choice.Value))
                throw new ConflictException("NotificationGroupMandatory");

            var saved = await _uow.DbContext.NotificationSettings.AsTracking()
                .Where(s => s.UserId == userId)
                .ToDictionaryAsync(s => s.Group);
            foreach (var (group, isEnabled) in choices)
            {
                if (saved.TryGetValue(group.Key, out var setting))
                    setting.IsEnabled = isEnabled;
                else
                    _uow.DbContext.NotificationSettings.Add(new NotificationSetting { UserId = userId, Group = group.Key, IsEnabled = isEnabled });
            }

            await SaveSettingsAsync();
        }

        /// <summary>Two saves of the same user at once can both add a group's row; the unique index refuses the second.</summary>
        private async Task SaveSettingsAsync()
        {
            try
            {
                await _uow.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (exception.IsUniqueViolation())
            {
                throw new ConflictException("ConcurrencyFailure");
            }
        }
    }
}
