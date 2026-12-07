using Helper;
using Microsoft.Extensions.Logging;

namespace BLL.Infrastructure.Email
{
    /// <summary>An email to one user. Kind names the email in logs; the body may hold a secret link.</summary>
    public record EmailMessage(string ToUserId, string ToAddress, string Kind, string Subject, string Body);

    public interface IEmailSender : IScopedService
    {
        Task SendAsync(EmailMessage message);
    }

    /// <summary>
    /// Used until the SMTP settings exist: writes only that an email was due (kind and user id),
    /// never the address, subject, or body, because the body can hold a reset link.
    /// </summary>
    public class LogOnlyEmailSender : IEmailSender
    {
        private readonly ILogger<LogOnlyEmailSender> _logger;

        public LogOnlyEmailSender(ILogger<LogOnlyEmailSender> logger)
        {
            _logger = logger;
        }

        public Task SendAsync(EmailMessage message)
        {
            _logger.LogInformation("Email '{Kind}' to user {UserId} was not sent: SMTP is not configured.", message.Kind, message.ToUserId);
            return Task.CompletedTask;
        }
    }
}
