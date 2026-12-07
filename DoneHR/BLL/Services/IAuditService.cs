using BLL.ViewModels.Audit;
using Helper;

namespace BLL.Services
{
    public interface IAuditService : IScopedService
    {
        Task<(List<AuditLogVM> Entries, int TotalCount)> GetAuditLogAsync(GetAuditLogVM model);
        Task<(List<SensitiveViewVM> Views, int TotalCount)> GetSensitiveViewsAsync(GetSensitiveViewsVM model);
    }
}
