using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LeadFinder.Core.Configuration;

namespace LeadFinder.Core.Services;

/// <summary>
/// File-based settings storage under %AppData%\LeadFinder. The API key is protected
/// with Windows DPAPI (current-user scope) so it cannot be read by other accounts
/// or by simply copying the file to another machine.
/// </summary>
public sealed class SettingsService : ISettingsService
{
    private static readonly byte[] ApiKeyEntropy = Encoding.UTF8.GetBytes("LeadFinder.ApiKey.v1");
    private static readonly byte[] DbPasswordEntropy = Encoding.UTF8.GetBytes("LeadFinder.DbPassword.v1");
    private static readonly byte[] OpenAiApiKeyEntropy = Encoding.UTF8.GetBytes("LeadFinder.OpenAiApiKey.v1");
    private static readonly byte[] SmtpPasswordEntropy = Encoding.UTF8.GetBytes("LeadFinder.SmtpPassword.v1");

    private readonly string _settingsPath;
    private readonly string _apiKeyPath;
    private readonly string _dbPasswordPath;
    private readonly string _openAiApiKeyPath;
    private readonly string _smtpPasswordPath;

    public AppSettings Settings { get; private set; }

    public SettingsService()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "LeadFinder");
        Directory.CreateDirectory(folder);

        _settingsPath = Path.Combine(folder, "settings.json");
        _apiKeyPath = Path.Combine(folder, "apikey.dat");
        _dbPasswordPath = Path.Combine(folder, "dbpassword.dat");
        _openAiApiKeyPath = Path.Combine(folder, "openai-apikey.dat");
        _smtpPasswordPath = Path.Combine(folder, "smtp-password.dat");

        Settings = Load();
    }

    private AppSettings Load()
    {
        if (!File.Exists(_settingsPath))
        {
            return new AppSettings();
        }

        try
        {
            var json = File.ReadAllText(_settingsPath);
            return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public void SaveSettings(AppSettings settings)
    {
        Settings = settings;
        var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_settingsPath, json);
    }

    public string? GetApiKey() => ReadProtectedFile(_apiKeyPath, ApiKeyEntropy);

    public void SaveApiKey(string apiKey) => WriteProtectedFile(_apiKeyPath, apiKey, ApiKeyEntropy);

    public string? GetDbPassword() => ReadProtectedFile(_dbPasswordPath, DbPasswordEntropy);

    public void SaveDbPassword(string password) => WriteProtectedFile(_dbPasswordPath, password, DbPasswordEntropy);

    public string? GetOpenAiApiKey() => ReadProtectedFile(_openAiApiKeyPath, OpenAiApiKeyEntropy);

    public void SaveOpenAiApiKey(string apiKey) => WriteProtectedFile(_openAiApiKeyPath, apiKey, OpenAiApiKeyEntropy);

    public string? GetSmtpPassword() => ReadProtectedFile(_smtpPasswordPath, SmtpPasswordEntropy);

    public void SaveSmtpPassword(string password) => WriteProtectedFile(_smtpPasswordPath, password, SmtpPasswordEntropy);

    private static string? ReadProtectedFile(string path, byte[] entropy)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            var protectedBytes = File.ReadAllBytes(path);
            var plainBytes = ProtectedData.Unprotect(protectedBytes, entropy, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(plainBytes);
        }
        catch
        {
            return null;
        }
    }

    private static void WriteProtectedFile(string path, string value, byte[] entropy)
    {
        var plainBytes = Encoding.UTF8.GetBytes(value);
        var protectedBytes = ProtectedData.Protect(plainBytes, entropy, DataProtectionScope.CurrentUser);
        File.WriteAllBytes(path, protectedBytes);
    }
}
