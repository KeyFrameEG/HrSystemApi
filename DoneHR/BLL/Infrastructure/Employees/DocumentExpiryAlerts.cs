using BLL.Infrastructure.Auth;
using BLL.Infrastructure.Jobs;
using BLL.Infrastructure.Notifications;
using BLL.Infrastructure.Settings;
using BLL.MangmentOpreation;
using DAL;
using DAL.Entities.Employees;
using DAL.Seeder;
using Helper.Auth;
using Microsoft.EntityFrameworkCore;

namespace BLL.Infrastructure.Employees
{
    /// <summary>
    /// Every day, each current document of an employee in service whose expiry comes within
    /// Alerts.DocumentExpiryDays is announced once to the holders of HrDocument.Manage who see the employee.
    /// ExpiryAlertedFor keeps the expiry date announced, so a corrected date or a renewed document is
    /// announced again and a missed day is caught up. A document saved already expired (history) is not
    /// announced. The text names the employee's code and the date, never the document's file.
    /// </summary>
    public class DocumentExpiryAlerts : IRecurringJob
    {
        public const string NotificationType = "DocumentExpiring";

        private readonly IUnitOfWork _uow;
        private readonly INotificationDispatcher _notifications;
        private readonly IHrSettings _settings;

        public DocumentExpiryAlerts(IUnitOfWork uow, INotificationDispatcher notifications, IHrSettings settings)
        {
            _uow = uow;
            _notifications = notifications;
            _settings = settings;
        }

        public string Id => "Documents.ExpiryAlerts";

        public string Cron => "15 0 * * *";

        public int Phase => 3;

        private sealed record Holder(string UserId, bool SeesAll);

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            var context = _uow.DbContext;
            var today = HrSettings.Today;
            var limit = today.AddDays(int.Parse(await _settings.GetAsync(SettingKeys.DocumentExpiryDays)));
            var due = await context.EmployeeDocuments.AsTracking()
                .Where(d => d.ReplacedById == null && d.ExpiryDate >= today && d.ExpiryDate <= limit && d.ExpiryAlertedFor != d.ExpiryDate
                    && ServiceStatuses.InService.Contains(d.Employee.ServiceStatus))
                .Include(d => d.Employee)
                .OrderBy(d => d.ExpiryDate).ThenBy(d => d.Id)
                .ToListAsync(cancellationToken);
            if (due.Count == 0)
                return;

            var holders = await HoldersAsync(context);
            foreach (var document in due)
            {
                var recipients = await RecipientsAsync(context, holders, document.EmployeeId, today);
                await _notifications.NotifyAsync(new NotificationRequest(
                    NotificationType,
                    recipients,
                    new Dictionary<string, string> { ["code"] = document.Employee.Code, ["date"] = document.ExpiryDate!.Value.ToString("yyyy-MM-dd") },
                    new NotificationTarget("EmployeeDocument", document.Id)));
                document.ExpiryAlertedFor = document.ExpiryDate;
                await _uow.SaveChangesAsync();
            }
        }

        /// <summary>Active users holding HrDocument.Manage; SeesAll when a role of theirs also gives HrEmployee.ViewAll.</summary>
        private static async Task<List<Holder>> HoldersAsync(Context context)
        {
            var managing = context.RoleIdsGranting(Permission.HrDocument.Manage);
            var seeingAll = context.RoleIdsGranting(Permission.HrEmployee.ViewAll);
            return await context.Users
                .Where(u => u.IsActive && context.UserRoles.Any(ur => ur.UserId == u.Id && managing.Contains(ur.RoleId)))
                .Select(u => new Holder(u.Id, context.UserRoles.Any(ur => ur.UserId == u.Id && seeingAll.Contains(ur.RoleId))))
                .ToListAsync();
        }

        private static async Task<List<string>> RecipientsAsync(Context context, List<Holder> holders, int employeeId, DateOnly today)
        {
            var recipients = holders.Where(h => h.SeesAll).Select(h => h.UserId).ToList();
            foreach (var holder in holders.Where(h => !h.SeesAll))
            {
                if (await context.ScopedEmployeeIds(holder.UserId, today).AnyAsync(s => s.EmployeeId == employeeId))
                    recipients.Add(holder.UserId);
            }
            return recipients;
        }
    }
}
