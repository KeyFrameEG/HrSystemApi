using System.Security.Claims;
using Helper;
using Helper.Auth;

namespace API.Services
{
    /// <summary>The signed-in user of the request, read from the access token claims.</summary>
    public class CurrentUser : ICurrentUser
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUser(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

        public string? UserId => Principal?.FindFirstValue(HrClaimTypes.UserId);

        public int? SessionId => int.TryParse(Principal?.FindFirstValue(HrClaimTypes.SessionId), out var id) ? id : null;

        public bool IsSystemAdmin => Principal?.IsSystemAdmin() == true;

        public bool HasAnyPermission(params string[] permissions) => Principal?.HasAnyPermission(permissions) == true;
    }
}
