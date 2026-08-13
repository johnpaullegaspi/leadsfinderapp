using LeadFinder.Core.Models;

namespace LeadFinder.Core.Services;

/// <summary>
/// Sends outgoing email (proposal emails, and a settings-screen connectivity test) over SMTP.
/// </summary>
public interface IEmailSenderService
{
    /// <summary>Sends an HTML email to a single recipient.</summary>
    Task SendAsync(string toEmail, string toName, string subject, string htmlBody, SmtpConfig config, CancellationToken cancellationToken);

    /// <summary>Sends a short test message to the configured From address, to verify SMTP settings work end to end.</summary>
    Task SendTestEmailAsync(SmtpConfig config, CancellationToken cancellationToken);
}
