namespace LeadFinder.Core.Models;

/// <summary>
/// SMTP connection details used to send proposal emails. The password is passed in already
/// decrypted by the caller — <see cref="Services.ISettingsService"/> is what keeps it encrypted
/// at rest, the same DPAPI pattern used for the Google API key and the SQL Server password.
/// </summary>
public sealed class SmtpConfig
{
    public required string Host { get; init; }
    public required int Port { get; init; }
    public required bool UseSsl { get; init; }
    public required string Username { get; init; }
    public required string Password { get; init; }
    public required string FromEmail { get; init; }
    public required string FromName { get; init; }
}
