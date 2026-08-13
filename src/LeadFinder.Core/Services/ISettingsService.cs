using LeadFinder.Core.Configuration;

namespace LeadFinder.Core.Services;

/// <summary>
/// Reads and persists user preferences and the encrypted Google API key.
/// </summary>
public interface ISettingsService
{
    AppSettings Settings { get; }

    string? GetApiKey();

    void SaveApiKey(string apiKey);

    /// <summary>The SQL Server password for "Save to DB" (only used when not using Windows Authentication).</summary>
    string? GetDbPassword();

    void SaveDbPassword(string password);

    /// <summary>The OpenAI API key used to generate proposal emails.</summary>
    string? GetOpenAiApiKey();

    void SaveOpenAiApiKey(string apiKey);

    /// <summary>The SMTP account password used to send proposal emails.</summary>
    string? GetSmtpPassword();

    void SaveSmtpPassword(string password);

    void SaveSettings(AppSettings settings);
}
