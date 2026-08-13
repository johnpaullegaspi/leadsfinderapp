using LeadFinder.Core.Exceptions;
using LeadFinder.Core.Models;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace LeadFinder.Core.Services;

/// <summary>
/// Sends email via SMTP using MailKit, which — unlike the older <c>System.Net.Mail</c> APIs —
/// is actively maintained and handles STARTTLS/implicit-SSL negotiation reliably against
/// providers like Gmail.
/// </summary>
public sealed class MailKitEmailSenderService : IEmailSenderService
{
    public Task SendAsync(string toEmail, string toName, string subject, string htmlBody, SmtpConfig config, CancellationToken cancellationToken)
        => SendMessageAsync(BuildMessage(toEmail, toName, subject, htmlBody, config), config, cancellationToken);

    public Task SendTestEmailAsync(SmtpConfig config, CancellationToken cancellationToken)
    {
        const string body = "<p>This is a test email from Lead Finder confirming your SMTP settings are working.</p>";
        var message = BuildMessage(config.FromEmail, config.FromName, "Lead Finder — SMTP test email", body, config);
        return SendMessageAsync(message, config, cancellationToken);
    }

    private static MimeMessage BuildMessage(string toEmail, string toName, string subject, string htmlBody, SmtpConfig config)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(config.FromName, config.FromEmail));
        message.To.Add(string.IsNullOrWhiteSpace(toName) ? MailboxAddress.Parse(toEmail) : new MailboxAddress(toName, toEmail));
        message.Subject = subject;
        message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();
        return message;
    }

    private static async Task SendMessageAsync(MimeMessage message, SmtpConfig config, CancellationToken cancellationToken)
    {
        try
        {
            using var client = new SmtpClient();
            var socketOptions = config.UseSsl ? SecureSocketOptions.Auto : SecureSocketOptions.None;
            await client.ConnectAsync(config.Host, config.Port, socketOptions, cancellationToken);

            if (!string.IsNullOrWhiteSpace(config.Username))
            {
                await client.AuthenticateAsync(config.Username, config.Password, cancellationToken);
            }

            await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new LeadFinderException($"Could not send the email: {ex.Message}", ex);
        }
    }
}
