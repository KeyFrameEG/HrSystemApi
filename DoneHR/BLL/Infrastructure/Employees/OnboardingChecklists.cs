using BLL.Infrastructure.Notifications;
using BLL.Infrastructure.Settings;
using BLL.MangmentOpreation;
using DAL.Entities.Employees;
using Helper;
using Helper.Auth;
using Microsoft.EntityFrameworkCore;

namespace BLL.Infrastructure.Employees
{
    /// <summary>
    /// Makes a new employee's onboarding checklist from the template and tells each owner of an item.
    /// CreateAsync runs inside the creation's transaction; NotifyOwnersAsync runs after it commits.
    /// </summary>
    public interface IOnboardingChecklists : IScopedService
    {
        /// <summary>False when the template has no items, so no checklist was made.</summary>
        Task<bool> CreateAsync(int employeeId, DateOnly startDate, int? managerEmployeeId);

        Task NotifyOwnersAsync(int employeeId);
    }

    public class OnboardingChecklists : IOnboardingChecklists
    {
        public const string NotificationType = "OnboardingItemsAssigned";

        private readonly IUnitOfWork _uow;
        private readonly INotificationDispatcher _notifications;

        public OnboardingChecklists(IUnitOfWork uow, INotificationDispatcher notifications)
        {
            _uow = uow;
            _notifications = notifications;
        }

        public async Task<bool> CreateAsync(int employeeId, DateOnly startDate, int? managerEmployeeId)
        {
            var context = _uow.DbContext;
            var template = await context.OnboardingTemplateItems.OrderBy(i => i.SortOrder).ThenBy(i => i.Id).ToListAsync();
            if (template.Count == 0)
                return false;

            var managerUserId = managerEmployeeId == null
                ? null
                : await context.Users.Where(u => u.EmployeeId == managerEmployeeId && u.IsActive).Select(u => u.Id).FirstOrDefaultAsync();
            context.OnboardingChecklists.Add(new OnboardingChecklist
            {
                EmployeeId = employeeId,
                Items = [.. template.Select(item => ItemOf(item, startDate, managerUserId))],
            });
            await _uow.SaveChangesAsync();
            return true;
        }

        public async Task NotifyOwnersAsync(int employeeId)
        {
            var checklist = await _uow.DbContext.OnboardingChecklists.Where(c => c.EmployeeId == employeeId)
                .Select(c => new { c.Employee.Code, Items = c.Items.Select(i => new ItemOwner(i.OwnerKind, i.OwnerUserId, i.OwnerRoleId, i.DueDate)).ToList() })
                .SingleAsync();

            foreach (var (userId, dueDates) in await DueDatesByOwnerAsync(employeeId, checklist.Items))
                await _notifications.NotifyAsync(new NotificationRequest(
                    NotificationType,
                    [userId],
                    new Dictionary<string, string> { ["code"] = checklist.Code, ["count"] = dueDates.Count.ToString(), ["date"] = dueDates.Min().ToString("yyyy-MM-dd") },
                    new NotificationTarget("OnboardingChecklist", employeeId)));
        }

        private sealed record ItemOwner(OnboardingOwnerKind Kind, string? UserId, string? RoleId, DateOnly DueDate);

        /// <summary>Each owner's due dates, so an owner of several items gets one notification.</summary>
        private async Task<Dictionary<string, List<DateOnly>>> DueDatesByOwnerAsync(int employeeId, List<ItemOwner> items)
        {
            var hrUserIds = items.Any(i => i.Kind == OnboardingOwnerKind.Hr)
                ? await (await ScopedHolders.LoadAsync(_uow.DbContext, Permission.HrOnboarding.Manage)).SeeingAsync(employeeId, HrSettings.Today)
                : [];
            var dueByUser = new Dictionary<string, List<DateOnly>>();
            foreach (var item in items)
            {
                var owners = item.Kind == OnboardingOwnerKind.Hr ? hrUserIds
                    : item.RoleId != null ? await RoleUserIdsAsync(item.RoleId)
                    : [item.UserId!];
                foreach (var userId in owners)
                {
                    if (!dueByUser.TryGetValue(userId, out var dates))
                        dueByUser[userId] = dates = [];
                    dates.Add(item.DueDate);
                }
            }
            return dueByUser;
        }

        /// <summary>A line manager item goes to HR when the employee has no manager with an active account.</summary>
        private static OnboardingItem ItemOf(OnboardingTemplateItem item, DateOnly startDate, string? managerUserId)
        {
            var toHr = item.OwnerKind == OnboardingOwnerKind.LineManager && managerUserId == null;
            return new OnboardingItem
            {
                TitleAr = item.TitleAr,
                TitleEn = item.TitleEn,
                OwnerKind = toHr ? OnboardingOwnerKind.Hr : item.OwnerKind,
                OwnerUserId = item.OwnerKind == OnboardingOwnerKind.LineManager ? managerUserId : item.OwnerUserId,
                OwnerRoleId = item.OwnerRoleId,
                DueDate = startDate.AddDays(item.OffsetDays),
                Status = OnboardingItemStatus.NotStarted,
                RequiresProof = item.RequiresProof,
                SortOrder = item.SortOrder,
            };
        }

        private Task<List<string>> RoleUserIdsAsync(string roleId)
        {
            var context = _uow.DbContext;
            return context.Users.Where(u => u.IsActive && context.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == roleId))
                .Select(u => u.Id).ToListAsync();
        }
    }
}
