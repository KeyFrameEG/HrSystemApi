using Helper.Auth;
using Microsoft.AspNetCore.SignalR;

namespace API.Services.Notifications
{
    /// <summary>The token's user id claim names the SignalR user, so Clients.User(id) reaches that user's connections.</summary>
    public class HubUserIdProvider : IUserIdProvider
    {
        public string? GetUserId(HubConnectionContext connection) => connection.User.FindFirst(HrClaimTypes.UserId)?.Value;
    }
}
