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

    void SaveSettings(AppSettings settings);
}
