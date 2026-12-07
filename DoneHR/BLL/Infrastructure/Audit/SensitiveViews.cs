using DAL;
using DAL.Entities.Audit;
using Helper;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace BLL.Infrastructure.Audit
{
    /// <summary>The field groups whose every view is logged (plan section 4.5).</summary>
    public static class SensitiveFieldGroups
    {
        public const string Identity = "Identity";
        public const string Bank = "Bank";
        public const string SalaryPackage = "SalaryPackage";
        public const string Payslip = "Payslip";
    }

    /// <summary>
    /// A service calls it before it returns a sensitive field group of an employee (SEC-04). It saves
    /// at once in its own context, so the caller's unsaved changes are never saved from here; a failure
    /// fails the request, so no sensitive data is shown without its log row.
    /// </summary>
    public interface ISensitiveViewLogger : IScopedService
    {
        Task LogAsync(int employeeId, string fieldGroup);
    }

    public class SensitiveViewLogger : ISensitiveViewLogger
    {
        private readonly DbContextOptions<Context> _options;
        private readonly ICurrentUser _currentUser;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public SensitiveViewLogger(DbContextOptions<Context> options, ICurrentUser currentUser, IHttpContextAccessor httpContextAccessor)
        {
            _options = options;
            _currentUser = currentUser;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task LogAsync(int employeeId, string fieldGroup)
        {
            var request = _httpContextAccessor.HttpContext?.Request;
            await using var context = new Context(_options, _currentUser);
            context.SensitiveViewLogs.Add(new SensitiveViewLog
            {
                EmployeeId = employeeId,
                FieldGroup = fieldGroup,
                Endpoint = request == null ? string.Empty : $"{request.Method} {request.Path}",
            });
            await context.SaveChangesAsync();
        }
    }
}
