using System.Security.Claims;
using DAL.Entities.Files;
using Helper;

namespace BLL.Infrastructure.Files
{
    /// <summary>
    /// Who may open the files of one area, registered by the part that owns the area (an employee's
    /// documents follow the employee scope, a request's attachments follow the request). A class that
    /// implements it in the BLL is registered by convention. A file of an area with no rule opens for
    /// a System Admin only.
    /// </summary>
    public interface IFileAccessRule : IScopedService
    {
        FileArea Area { get; }

        Task<bool> CanOpenAsync(ClaimsPrincipal user, StoredFile file);
    }
}
