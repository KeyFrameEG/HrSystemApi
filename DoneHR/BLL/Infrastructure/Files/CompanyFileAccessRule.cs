using System.Security.Claims;
using DAL.Entities.Files;

namespace BLL.Infrastructure.Files
{
    /// <summary>The company logo appears on every letter and payslip, so every signed-in user may open it.</summary>
    public class CompanyFileAccessRule : IFileAccessRule
    {
        public FileArea Area => FileArea.Company;

        public Task<bool> CanOpenAsync(ClaimsPrincipal user, StoredFile file) =>
            Task.FromResult(user.Identity?.IsAuthenticated == true);
    }
}
