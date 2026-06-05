using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity.UI.Services;

namespace webanhang.Services
{
    /// <summary>
    /// No‑op email sender used when email functionality is not required.
    /// Implements the built‑in IEmailSender interface so that Identity can resolve the service.
    /// </summary>
    public class NoOpEmailSender : IEmailSender
    {
        public Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            // Intentionally do nothing – the application does not send emails.
            return Task.CompletedTask;
        }
    }
}
