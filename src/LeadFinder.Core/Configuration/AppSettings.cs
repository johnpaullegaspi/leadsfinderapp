namespace LeadFinder.Core.Configuration;

/// <summary>
/// Persisted user preferences. The Google API key and SQL Server password are stored
/// separately, encrypted — never in this file.
/// </summary>
public sealed class AppSettings
{
    public string DefaultLocation { get; set; } = string.Empty;
    public double DefaultRadius { get; set; } = 10;
    public bool DefaultUnitIsMiles { get; set; } = true;

    // Whether a search only keeps businesses with a discoverable email address (checked) or
    // keeps every business found regardless of email (unchecked). See SearchCriteria.RequireEmail.
    public bool DefaultRequireEmail { get; set; } = true;

    // SQL Server connection details for "Save to DB". The password (when not using Windows
    // Authentication) is stored separately via SettingsService, encrypted with DPAPI.
    public string DbServer { get; set; } = string.Empty;
    public string DbDatabase { get; set; } = "LeadFinderDb";
    public bool DbUseWindowsAuth { get; set; } = true;
    public string DbUsername { get; set; } = string.Empty;

    // OpenAI model used to write proposal emails. The API key is stored separately via
    // SettingsService, encrypted with DPAPI.
    public string OpenAiModel { get; set; } = "gpt-5-mini";

    // SMTP connection details for sending proposal emails. The password is stored separately
    // via SettingsService, encrypted with DPAPI.
    public string SmtpHost { get; set; } = "smtp.gmail.com";
    public int SmtpPort { get; set; } = 587;
    public bool SmtpUseSsl { get; set; } = true;
    public string SmtpUsername { get; set; } = string.Empty;
    public string SmtpFromName { get; set; } = "Paul Legaspi - Toggle Mind AI";
    public string SmtpFromEmail { get; set; } = string.Empty;
}
