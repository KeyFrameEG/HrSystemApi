using BLL.Infrastructure.Employees;
using BLL.MangmentOpreation;
using BLL.Services;
using BLL.ViewModels.Employees;
using DAL;
using DAL.Entities.Employees;
using Helper.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BLL.Business
{
    /// <summary>
    /// The job history of an employee (tab "وظيفة وتاريخ" of ش04): every record from the hire on, each with
    /// what changed from the one before, and the changes waiting for their date. For everyone who sees the
    /// employee; the job is not a restricted field group.
    /// </summary>
    public class BLL_JobHistoryService : IJobHistoryService
    {
        private readonly IUnitOfWork _uow;
        private readonly IEmployeeScope _scope;
        private readonly IJobChangeApplier _applier;

        public BLL_JobHistoryService(IUnitOfWork uow, IEmployeeScope scope, IJobChangeApplier applier)
        {
            _uow = uow;
            _scope = scope;
            _applier = applier;
        }

        private Context Db => _uow.DbContext;

        public async Task<List<JobHistoryItemVM>> GetHistoryAsync(GetHistoryVM model)
        {
            if (!await _scope.CanViewAsync(model.EmployeeId))
                throw new NotFoundException();

            var items = await AppliedAsync(model.EmployeeId);
            items.AddRange(await ScheduledAsync(model.EmployeeId));
            return [.. items
                .Where(i => (model.Types.Count == 0 || model.Types.Contains(i.Type))
                    && (model.From == null || i.EffectiveFrom >= model.From) && (model.To == null || i.EffectiveFrom <= model.To))
                .OrderByDescending(i => i.EffectiveFrom)
                .ThenByDescending(i => i.Status == nameof(JobChangeStatus.Scheduled))
                .ThenByDescending(i => i.Id)];
        }

        /// <summary>The records in order, each against the one before; who made it is who saved the change (the job applies scheduled ones).</summary>
        private async Task<List<JobHistoryItemVM>> AppliedAsync(int employeeId)
        {
            var records = Db.EmployeeJobRecords.Where(j => j.EmployeeId == employeeId).OrderBy(j => j.EffectiveFrom).ThenBy(j => j.Id);
            var cards = await records.Select(JobCards.Card).ToListAsync();
            var steps = await records.Select(j => new { j.Id, j.ChangeType, j.EffectiveFrom, j.EffectiveTo, j.Reason, j.CreatedBy, j.CreatedAt }).ToListAsync();
            var changes = await Db.JobChanges.Where(c => c.EmployeeId == employeeId && c.JobRecordId != null).ToDictionaryAsync(c => c.JobRecordId!.Value);
            var authors = await Db.AuthorsAsync(steps.Select(s => s.CreatedBy).Concat(changes.Values.Select(c => c.CreatedBy)));

            return [.. steps.Select((step, i) =>
            {
                var change = changes.GetValueOrDefault(step.Id);
                var item = new JobHistoryItemVM
                {
                    Id = step.Id,
                    Status = nameof(JobChangeStatus.Applied),
                    Type = step.ChangeType.ToString(),
                    EffectiveFrom = step.EffectiveFrom,
                    EffectiveTo = step.EffectiveTo,
                    Reason = step.Reason,
                    OverrideReason = change?.OverrideReason,
                    At = change?.CreatedAt ?? step.CreatedAt,
                    Changes = JobCards.Changes(i == 0 ? null : cards[i - 1], cards[i]),
                };
                if (change?.NewStatus is ServiceStatus status)
                    item.Changes.Add(JobCards.StatusChange(change.PreviousStatus, status));
                SetAuthor(item, change?.CreatedBy ?? step.CreatedBy, authors);
                return item;
            })];
        }

        private async Task<List<JobHistoryItemVM>> ScheduledAsync(int employeeId)
        {
            var changes = await Db.JobChanges.Where(c => c.EmployeeId == employeeId && c.Status == JobChangeStatus.Scheduled).ToListAsync();
            var authors = await Db.AuthorsAsync(changes.Select(c => c.CreatedBy));
            var items = new List<JobHistoryItemVM>();
            foreach (var change in changes)
            {
                var item = new JobHistoryItemVM
                {
                    Id = change.Id,
                    Status = nameof(JobChangeStatus.Scheduled),
                    Type = change.Type.ToString(),
                    EffectiveFrom = change.EffectiveDate,
                    Reason = change.Reason,
                    OverrideReason = change.OverrideReason,
                    At = change.CreatedAt,
                    Changes = await Db.PendingChangesAsync(_applier, change),
                };
                SetAuthor(item, change.CreatedBy, authors);
                items.Add(item);
            }
            return items;
        }

        private static void SetAuthor(JobHistoryItemVM item, string? userId, Dictionary<string, NamedRefVM> authors)
        {
            var author = userId == null ? null : authors.GetValueOrDefault(userId);
            item.ByNameAr = author?.NameAr;
            item.ByNameEn = author?.NameEn;
        }
    }
}
