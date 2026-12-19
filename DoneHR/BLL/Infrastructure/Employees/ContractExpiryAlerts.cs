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
    /// Every day, each standing fixed-term contract of an employee in service whose end comes within
    /// Alerts.ContractExpiryDays is announced once to the holders of HrContract.Manage who see the employee.
    /// A signed renewal or amendment takes the contract out of the list; a renewal still in draft does not.
    /// ExpiryAlertedFor keeps the end date announced, so a corrected end is announced again and a missed
    /// day is caught up. The text names the employee's code and the date, never the pay terms.
    /// </summary>
    public class ContractExpiryAlerts : IRecurringJob
    {
        public const string NotificationType = "ContractExpiring";

        private readonly IUnitOfWork _uow;
        private readonly INotificationDispatcher _notifications;
        private readonly IHrSettings _settings;

        public ContractExpiryAlerts(IUnitOfWork uow, INotificationDispatcher notifications, IHrSettings settings)
        {
            _uow = uow;
            _notifications = notifications;
            _settings = settings;
        }

        public string Id => "Contracts.ExpiryAlerts";

        public string Cron => "20 0 * * *";

        public int Phase => 3;

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            var context = _uow.DbContext;
            var today = HrSettings.Today;
            var limit = today.AddDays(int.Parse(await _settings.GetAsync(SettingKeys.ContractExpiryDays)));
            var due = await context.EmployeeContracts.AsTracking().Standing(context)
                .Where(c => c.EndDate >= today && c.EndDate <= limit && c.ExpiryAlertedFor != c.EndDate
                    && ServiceStatuses.InService.Contains(c.Employee.ServiceStatus))
                .Include(c => c.Employee)
                .OrderBy(c => c.EndDate).ThenBy(c => c.Id)
                .ToListAsync(cancellationToken);
            if (due.Count == 0)
                return;

            var holders = await ScopedHolders.LoadAsync(context, Permission.HrContract.Manage);
            foreach (var contract in due)
            {
                await _notifications.NotifyAsync(new NotificationRequest(
                    NotificationType,
                    await holders.SeeingAsync(contract.EmployeeId, today),
                    new Dictionary<string, string> { ["code"] = contract.Employee.Code, ["date"] = contract.EndDate!.Value.ToString("yyyy-MM-dd") },
                    new NotificationTarget("EmployeeContract", contract.Id)));
                contract.ExpiryAlertedFor = contract.EndDate;
                await _uow.SaveChangesAsync();
            }
        }
    }
}
