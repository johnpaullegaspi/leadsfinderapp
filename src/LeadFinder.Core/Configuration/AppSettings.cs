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

    // SQL Server connection details for "Save to DB". The password (when not using Windows
    // Authentication) is stored separately via SettingsService, encrypted with DPAPI.
    public string DbServer { get; set; } = string.Empty;
    public string DbDatabase { get; set; } = "LeadFinderDb";
    public bool DbUseWindowsAuth { get; set; } = true;
    public string DbUsername { get; set; } = string.Empty;
}
