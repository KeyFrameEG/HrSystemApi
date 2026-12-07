using System.Text.Json;
using BLL.MangmentOpreation;
using BLL.Services;
using BLL.ViewModels.Audit;
using DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace BLL.Business
{
    /// <summary>Reads the audit log and the sensitive-view log, newest first; both are only ever added to.</summary>
    public class BLL_AuditService : IAuditService
    {
        private static readonly JsonSerializerOptions ChangeJson = new() { PropertyNameCaseInsensitive = true };

        private readonly IUnitOfWork _uow;

        public BLL_AuditService(IUnitOfWork uow)
        {
            _uow = uow;
        }

        public async Task<(List<AuditLogVM> Entries, int TotalCount)> GetAuditLogAsync(GetAuditLogVM model)
        {
            var query = InPeriod(_uow.DbContext.AuditLogs, model.From, model.To);
            if (!string.IsNullOrWhiteSpace(model.EntityType))
                query = query.Where(a => a.EntityType == model.EntityType.Trim());
            if (!string.IsNullOrWhiteSpace(model.EntityId))
                query = query.Where(a => a.EntityId == model.EntityId.Trim());
            if (!string.IsNullOrWhiteSpace(model.UserId))
                query = query.Where(a => a.CreatedBy == model.UserId);

            var totalCount = await query.CountAsync();
            var rows = await query
                .OrderByDescending(a => a.Id)
                .Skip((model.PageNumber - 1) * model.PageSize)
                .Take(model.PageSize)
                .Select(a => new
                {
                    a.Id, a.EntityType, a.EntityId, a.Action, a.Changes, a.CreatedBy, a.CreatedAt,
                    UserName = _uow.DbContext.Users.Where(u => u.Id == a.CreatedBy).Select(u => u.UserName).FirstOrDefault(),
                })
                .ToListAsync();

            var entries = rows.Select(a => new AuditLogVM
            {
                Id = a.Id,
                EntityType = a.EntityType,
                EntityId = a.EntityId,
                Action = a.Action,
                Changes = JsonSerializer.Deserialize<List<AuditChangeVM>>(a.Changes, ChangeJson) ?? [],
                UserId = a.CreatedBy,
                UserName = a.UserName,
                At = a.CreatedAt,
            }).ToList();
            return (entries, totalCount);
        }

        public async Task<(List<SensitiveViewVM> Views, int TotalCount)> GetSensitiveViewsAsync(GetSensitiveViewsVM model)
        {
            var query = InPeriod(_uow.DbContext.SensitiveViewLogs, model.From, model.To);
            if (model.EmployeeId != null)
                query = query.Where(v => v.EmployeeId == model.EmployeeId);
            if (!string.IsNullOrWhiteSpace(model.UserId))
                query = query.Where(v => v.CreatedBy == model.UserId);

            var totalCount = await query.CountAsync();
            var views = await query
                .OrderByDescending(v => v.Id)
                .Skip((model.PageNumber - 1) * model.PageSize)
                .Take(model.PageSize)
                .Select(v => new SensitiveViewVM
                {
                    Id = v.Id,
                    EmployeeId = v.EmployeeId,
                    FieldGroup = v.FieldGroup,
                    Endpoint = v.Endpoint,
                    UserId = v.CreatedBy,
                    UserName = _uow.DbContext.Users.Where(u => u.Id == v.CreatedBy).Select(u => u.UserName).FirstOrDefault(),
                    At = v.CreatedAt,
                })
                .ToListAsync();
            return (views, totalCount);
        }

        /// <summary>From and To are whole UTC days, both included.</summary>
        private static IQueryable<T> InPeriod<T>(IQueryable<T> query, DateOnly? from, DateOnly? to) where T : BaseEntity
        {
            if (from != null)
            {
                var start = from.Value.ToDateTime(TimeOnly.MinValue);
                query = query.Where(e => e.CreatedAt >= start);
            }

            if (to != null)
            {
                var end = to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
                query = query.Where(e => e.CreatedAt < end);
            }

            return query;
        }
    }
}
