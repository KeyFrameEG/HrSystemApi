using BLL.Infrastructure.Jobs;
using BLL.Infrastructure.Notifications;
using BLL.Infrastructure.Settings;
using BLL.MangmentOpreation;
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

            var holders = await ScopedHolders.LoadAsync(context, Permission.HrDocument.Manage);
            foreach (var document in due)
            {
                await _notifications.NotifyAsync(new NotificationRequest(
                    NotificationType,
                    await holders.SeeingAsync(document.EmployeeId, today),
                    new Dictionary<string, string> { ["code"] = document.Employee.Code, ["date"] = document.ExpiryDate!.Value.ToString("yyyy-MM-dd") },
                    new NotificationTarget("EmployeeDocument", document.Id)));
                document.ExpiryAlertedFor = document.ExpiryDate;
                await _uow.SaveChangesAsync();
            }
        }
    }
}
