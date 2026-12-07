using Hangfire.Dashboard;

namespace API.Services
{
    /// <summary>
    /// The Hangfire dashboard is for System Admins only (pattern of Done's filter). A browser cannot send
    /// the token in a header, so the first page is opened with ?access_token=; the token is then kept in
    /// an HttpOnly cookie limited to the dashboard path for the dashboard's own requests.
    /// </summary>
    public class HangfireAuthorizationFilter : IDashboardAuthorizationFilter
    {
        public const string Path = "/hangfire";
        public const string TokenCookie = "hr_dashboard_token";

        public bool Authorize(DashboardContext context)
        {
            var http = context.GetHttpContext();
            if (http.User.Identity?.IsAuthenticated != true || !http.User.IsSystemAdmin())
                return false;

            var queryToken = http.Request.Query["access_token"].ToString();
            if (queryToken.Length > 0)
            {
                http.Response.Cookies.Append(TokenCookie, queryToken, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = http.Request.IsHttps,
                    SameSite = SameSiteMode.Strict,
                    Path = Path,
                });
            }

            return true;
        }
    }
}
