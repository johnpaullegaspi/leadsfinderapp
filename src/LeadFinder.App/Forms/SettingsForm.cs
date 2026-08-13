using System.Diagnostics;
using LeadFinder.App.Theming;
using LeadFinder.Core.Configuration;
using LeadFinder.Core.Models;
using LeadFinder.Core.Services;

namespace LeadFinder.App.Forms;

/// <summary>
/// Lets the user configure the Google API key (Places + Geocoding), optionally the local SQL
/// Server connection used by "Save to DB", and the OpenAI + SMTP credentials used by "Send
/// Proposal". All API keys and passwords are encrypted via <see cref="ISettingsService"/>;
/// everything else is saved in plain settings.json.
/// </summary>
public sealed class SettingsForm : Form
{
    private const string GoogleCredentialsUrl = "https://console.cloud.google.com/apis/credentials";
    private const string OpenAiKeysUrl = "https://platform.openai.com/api-keys";

    private readonly ISettingsService _settingsService;
    private readonly ILeadRepository _leadRepository;
    private readonly IEmailSenderService _emailSenderService;

    // Google API tab
    private readonly TextBox _apiKeyTextBox;
    private readonly CheckBox _showKeyCheckBox;
    private readonly LinkLabel _getKeyLink;

    // Database tab
    private readonly TextBox _dbServerTextBox;
    private readonly TextBox _dbDatabaseTextBox;
    private readonly CheckBox _dbWindowsAuthCheckBox;
    private readonly Label _dbUsernameLabel;
    private readonly TextBox _dbUsernameTextBox;
    private readonly Label _dbPasswordLabel;
    private readonly TextBox _dbPasswordTextBox;
    private readonly Button _testConnectionButton;
    private readonly Label _dbStatusLabel;

    // Proposals & Email tab
    private readonly TextBox _openAiKeyTextBox;
    private readonly CheckBox _showOpenAiKeyCheckBox;
    private readonly TextBox _openAiModelTextBox;
    private readonly TextBox _smtpHostTextBox;
    private readonly TextBox _smtpPortTextBox;
    private readonly CheckBox _smtpUseSslCheckBox;
    private readonly TextBox _smtpUsernameTextBox;
    private readonly TextBox _smtpPasswordTextBox;
    private readonly TextBox _smtpFromNameTextBox;
    private readonly Button _sendTestEmailButton;
    private readonly Label _emailStatusLabel;

    private readonly Button _saveButton;
    private readonly Button _cancelButton;

    public SettingsForm(ISettingsService settingsService, ILeadRepository leadRepository, IEmailSenderService emailSenderService)
    {
        _settingsService = settingsService;
        _leadRepository = leadRepository;
        _emailSenderService = emailSenderService;

        Text = "Settings";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(460, 660);
        BackColor = Theme.Surface;
        Font = Theme.FontBase;
        ShowIcon = false;

        var tabs = new TabControl
        {
            Location = new Point(16, 16),
            Size = new Size(428, 566),
            Font = Theme.FontBase,
        };

        var apiTab = new TabPage("Google API") { BackColor = Theme.Surface, Padding = new Padding(16) };
        var dbTab = new TabPage("Database") { BackColor = Theme.Surface, Padding = new Padding(16) };
        var proposalsTab = new TabPage("Proposals && Email") { BackColor = Theme.Surface, Padding = new Padding(16), AutoScroll = true };
        tabs.TabPages.Add(apiTab);
        tabs.TabPages.Add(dbTab);
        tabs.TabPages.Add(proposalsTab);

        // ---------------- Google API tab ----------------

        var description = new Label
        {
            Text = "Lead Finder uses the Google Places and Geocoding APIs to search for businesses.\n" +
                   "Create a key in Google Cloud, then enable \"Places API (New)\" and \"Geocoding API\"\n" +
                   "with billing turned on (Google includes a monthly free credit).",
            Font = Theme.FontSmall,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(0, 0),
        };

        var keyLabel = new Label
        {
            Text = "API Key",
            Font = Theme.FontLabel,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(0, 72),
        };

        _apiKeyTextBox = new TextBox
        {
            Location = new Point(0, 92),
            Width = 392,
            UseSystemPasswordChar = true,
        };
        Theme.StyleTextBox(_apiKeyTextBox);

        _showKeyCheckBox = new CheckBox
        {
            Text = "Show key",
            Font = Theme.FontSmall,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(0, 122),
        };
        _showKeyCheckBox.CheckedChanged += (_, _) =>
            _apiKeyTextBox.UseSystemPasswordChar = !_showKeyCheckBox.Checked;

        _getKeyLink = new LinkLabel
        {
            Text = "Get an API key from Google Cloud Console",
            Font = Theme.FontSmall,
            AutoSize = true,
            Location = new Point(0, 152),
            LinkColor = Theme.Accent,
        };
        _getKeyLink.LinkClicked += (_, _) => OpenUrl(GoogleCredentialsUrl);

        apiTab.Controls.Add(description);
        apiTab.Controls.Add(keyLabel);
        apiTab.Controls.Add(_apiKeyTextBox);
        apiTab.Controls.Add(_showKeyCheckBox);
        apiTab.Controls.Add(_getKeyLink);

        // ---------------- Database tab ----------------

        var dbDescription = new Label
        {
            Text = "Optional: connect a local SQL Server database so \"Save to DB\" can store leads.\n" +
                   "Run sql/CreateDatabase.sql once first — the app will also create the table\n" +
                   "itself on first save if you skip that step.",
            Font = Theme.FontSmall,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(0, 0),
        };

        var serverLabel = new Label
        {
            Text = "Server",
            Font = Theme.FontLabel,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(0, 56),
        };
        _dbServerTextBox = new TextBox { Location = new Point(0, 76), Width = 392 };
        Theme.StyleTextBox(_dbServerTextBox);
        _dbServerTextBox.PlaceholderText = @"e.g. localhost, .\SQLEXPRESS, or (local)";

        var dbNameLabel = new Label
        {
            Text = "Database",
            Font = Theme.FontLabel,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(0, 106),
        };
        _dbDatabaseTextBox = new TextBox { Location = new Point(0, 126), Width = 392 };
        Theme.StyleTextBox(_dbDatabaseTextBox);

        _dbWindowsAuthCheckBox = new CheckBox
        {
            Text = "Use Windows Authentication",
            Font = Theme.FontBase,
            ForeColor = Theme.TextPrimary,
            AutoSize = true,
            Location = new Point(0, 158),
        };
        _dbWindowsAuthCheckBox.CheckedChanged += (_, _) => UpdateSqlAuthFieldsEnabled();

        _dbUsernameLabel = new Label
        {
            Text = "Username",
            Font = Theme.FontLabel,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(0, 190),
        };
        _dbUsernameTextBox = new TextBox { Location = new Point(0, 210), Width = 190 };
        Theme.StyleTextBox(_dbUsernameTextBox);

        _dbPasswordLabel = new Label
        {
            Text = "Password",
            Font = Theme.FontLabel,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(202, 190),
        };
        _dbPasswordTextBox = new TextBox { Location = new Point(202, 210), Width = 190, UseSystemPasswordChar = true };
        Theme.StyleTextBox(_dbPasswordTextBox);

        _testConnectionButton = new Button { Text = "Test Connection", Width = 150, Location = new Point(0, 246) };
        Theme.StyleSecondaryButton(_testConnectionButton);
        _testConnectionButton.Click += OnTestConnectionClick;

        _dbStatusLabel = new Label
        {
            Text = string.Empty,
            Font = Theme.FontSmall,
            AutoSize = true,
            MaximumSize = new Size(392, 0),
            Location = new Point(0, 286),
        };

        dbTab.Controls.Add(dbDescription);
        dbTab.Controls.Add(serverLabel);
        dbTab.Controls.Add(_dbServerTextBox);
        dbTab.Controls.Add(dbNameLabel);
        dbTab.Controls.Add(_dbDatabaseTextBox);
        dbTab.Controls.Add(_dbWindowsAuthCheckBox);
        dbTab.Controls.Add(_dbUsernameLabel);
        dbTab.Controls.Add(_dbUsernameTextBox);
        dbTab.Controls.Add(_dbPasswordLabel);
        dbTab.Controls.Add(_dbPasswordTextBox);
        dbTab.Controls.Add(_testConnectionButton);
        dbTab.Controls.Add(_dbStatusLabel);

        // ---------------- Proposals & Email tab ----------------

        var proposalsDescription = new Label
        {
            Text = "\"Send Proposal\" writes a personalized proposal with OpenAI, then emails it over SMTP.\n" +
                   "Both sections below are required before you can send a proposal.",
            Font = Theme.FontSmall,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(0, 0),
        };

        var aiSectionLabel = new Label
        {
            Text = "AI Proposal Writer (OpenAI)",
            Font = Theme.FontLabel,
            ForeColor = Theme.TextPrimary,
            AutoSize = true,
            Location = new Point(0, 52),
        };

        var openAiKeyLabel = new Label
        {
            Text = "API Key",
            Font = Theme.FontLabel,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(0, 74),
        };
        _openAiKeyTextBox = new TextBox { Location = new Point(0, 94), Width = 392, UseSystemPasswordChar = true };
        Theme.StyleTextBox(_openAiKeyTextBox);

        _showOpenAiKeyCheckBox = new CheckBox
        {
            Text = "Show key",
            Font = Theme.FontSmall,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(0, 124),
        };
        _showOpenAiKeyCheckBox.CheckedChanged += (_, _) =>
            _openAiKeyTextBox.UseSystemPasswordChar = !_showOpenAiKeyCheckBox.Checked;

        var getOpenAiKeyLink = new LinkLabel
        {
            Text = "Get an API key from the OpenAI platform",
            Font = Theme.FontSmall,
            AutoSize = true,
            Location = new Point(0, 146),
            LinkColor = Theme.Accent,
        };
        getOpenAiKeyLink.LinkClicked += (_, _) => OpenUrl(OpenAiKeysUrl);

        var modelLabel = new Label
        {
            Text = "Model",
            Font = Theme.FontLabel,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(0, 174),
        };
        _openAiModelTextBox = new TextBox { Location = new Point(0, 194), Width = 200 };
        Theme.StyleTextBox(_openAiModelTextBox);
        _openAiModelTextBox.PlaceholderText = "e.g. gpt-5-mini";

        var divider = new Panel { Location = new Point(0, 230), Size = new Size(392, 1), BackColor = Theme.Border };

        var emailSectionLabel = new Label
        {
            Text = "Email (SMTP)",
            Font = Theme.FontLabel,
            ForeColor = Theme.TextPrimary,
            AutoSize = true,
            Location = new Point(0, 242),
        };

        var hostLabel = new Label
        {
            Text = "SMTP Host",
            Font = Theme.FontLabel,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(0, 264),
        };
        _smtpHostTextBox = new TextBox { Location = new Point(0, 284), Width = 250 };
        Theme.StyleTextBox(_smtpHostTextBox);
        _smtpHostTextBox.PlaceholderText = "e.g. smtp.gmail.com";

        var portLabel = new Label
        {
            Text = "Port",
            Font = Theme.FontLabel,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(262, 264),
        };
        _smtpPortTextBox = new TextBox { Location = new Point(262, 284), Width = 130 };
        Theme.StyleTextBox(_smtpPortTextBox);

        _smtpUseSslCheckBox = new CheckBox
        {
            Text = "Use SSL/TLS (recommended)",
            Font = Theme.FontBase,
            ForeColor = Theme.TextPrimary,
            AutoSize = true,
            Location = new Point(0, 316),
        };

        var usernameLabel = new Label
        {
            Text = "Username (usually your full email address)",
            Font = Theme.FontLabel,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(0, 346),
        };
        _smtpUsernameTextBox = new TextBox { Location = new Point(0, 366), Width = 392 };
        Theme.StyleTextBox(_smtpUsernameTextBox);

        var smtpPasswordLabel = new Label
        {
            Text = "Password (an app password, not your regular login password, for Gmail)",
            Font = Theme.FontLabel,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(0, 394),
        };
        _smtpPasswordTextBox = new TextBox { Location = new Point(0, 414), Width = 392, UseSystemPasswordChar = true };
        Theme.StyleTextBox(_smtpPasswordTextBox);

        var fromNameLabel = new Label
        {
            Text = "From name (shown to recipients)",
            Font = Theme.FontLabel,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(0, 442),
        };
        _smtpFromNameTextBox = new TextBox { Location = new Point(0, 462), Width = 392 };
        Theme.StyleTextBox(_smtpFromNameTextBox);

        _sendTestEmailButton = new Button { Text = "Send Test Email", Width = 150, Location = new Point(0, 498) };
        Theme.StyleSecondaryButton(_sendTestEmailButton);
        _sendTestEmailButton.Click += OnSendTestEmailClick;

        _emailStatusLabel = new Label
        {
            Text = string.Empty,
            Font = Theme.FontSmall,
            AutoSize = true,
            MaximumSize = new Size(392, 0),
            Location = new Point(0, 538),
        };

        proposalsTab.Controls.Add(proposalsDescription);
        proposalsTab.Controls.Add(aiSectionLabel);
        proposalsTab.Controls.Add(openAiKeyLabel);
        proposalsTab.Controls.Add(_openAiKeyTextBox);
        proposalsTab.Controls.Add(_showOpenAiKeyCheckBox);
        proposalsTab.Controls.Add(getOpenAiKeyLink);
        proposalsTab.Controls.Add(modelLabel);
        proposalsTab.Controls.Add(_openAiModelTextBox);
        proposalsTab.Controls.Add(divider);
        proposalsTab.Controls.Add(emailSectionLabel);
        proposalsTab.Controls.Add(hostLabel);
        proposalsTab.Controls.Add(_smtpHostTextBox);
        proposalsTab.Controls.Add(portLabel);
        proposalsTab.Controls.Add(_smtpPortTextBox);
        proposalsTab.Controls.Add(_smtpUseSslCheckBox);
        proposalsTab.Controls.Add(usernameLabel);
        proposalsTab.Controls.Add(_smtpUsernameTextBox);
        proposalsTab.Controls.Add(smtpPasswordLabel);
        proposalsTab.Controls.Add(_smtpPasswordTextBox);
        proposalsTab.Controls.Add(fromNameLabel);
        proposalsTab.Controls.Add(_smtpFromNameTextBox);
        proposalsTab.Controls.Add(_sendTestEmailButton);
        proposalsTab.Controls.Add(_emailStatusLabel);

        // ---------------- Shared Save / Cancel ----------------

        _cancelButton = new Button { Text = "Cancel", Width = 100, Location = new Point(336, 598) };
        Theme.StyleSecondaryButton(_cancelButton);
        _cancelButton.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        _saveButton = new Button { Text = "Save", Width = 100, Location = new Point(226, 598) };
        Theme.StylePrimaryButton(_saveButton);
        _saveButton.Click += OnSaveClick;

        Controls.Add(tabs);
        Controls.Add(_cancelButton);
        Controls.Add(_saveButton);

        AcceptButton = _saveButton;
        CancelButton = _cancelButton;

        LoadCurrentValues();
        UpdateSqlAuthFieldsEnabled();
    }

    private void LoadCurrentValues()
    {
        _apiKeyTextBox.Text = _settingsService.GetApiKey() ?? string.Empty;

        var settings = _settingsService.Settings;
        _dbServerTextBox.Text = settings.DbServer;
        _dbDatabaseTextBox.Text = settings.DbDatabase;
        _dbWindowsAuthCheckBox.Checked = settings.DbUseWindowsAuth;
        _dbUsernameTextBox.Text = settings.DbUsername;
        _dbPasswordTextBox.Text = _settingsService.GetDbPassword() ?? string.Empty;

        _openAiKeyTextBox.Text = _settingsService.GetOpenAiApiKey() ?? string.Empty;
        _openAiModelTextBox.Text = settings.OpenAiModel;
        _smtpHostTextBox.Text = settings.SmtpHost;
        _smtpPortTextBox.Text = settings.SmtpPort.ToString();
        _smtpUseSslCheckBox.Checked = settings.SmtpUseSsl;
        _smtpUsernameTextBox.Text = settings.SmtpUsername;
        _smtpPasswordTextBox.Text = _settingsService.GetSmtpPassword() ?? string.Empty;
        _smtpFromNameTextBox.Text = settings.SmtpFromName;
    }

    private void UpdateSqlAuthFieldsEnabled()
    {
        var useSqlAuth = !_dbWindowsAuthCheckBox.Checked;
        _dbUsernameTextBox.Enabled = useSqlAuth;
        _dbPasswordTextBox.Enabled = useSqlAuth;
        _dbUsernameLabel.ForeColor = useSqlAuth ? Theme.TextSecondary : Theme.Border;
        _dbPasswordLabel.ForeColor = useSqlAuth ? Theme.TextSecondary : Theme.Border;
    }

    private async void OnTestConnectionClick(object? sender, EventArgs e)
    {
        if (_dbServerTextBox.Text.Trim().Length == 0 || _dbDatabaseTextBox.Text.Trim().Length == 0)
        {
            SetDbStatus("Enter a server and database name first.", isError: true);
            return;
        }

        _testConnectionButton.Enabled = false;
        SetDbStatus("Testing connection...", isError: false);
        Cursor = Cursors.WaitCursor;

        try
        {
            var connectionString = BuildConnectionStringFromForm();
            await _leadRepository.TestConnectionAsync(connectionString, CancellationToken.None);
            SetDbStatus("Connected successfully.", isError: false);
        }
        catch (Exception ex)
        {
            SetDbStatus(ex.Message, isError: true);
        }
        finally
        {
            Cursor = Cursors.Default;
            _testConnectionButton.Enabled = true;
        }
    }

    private string BuildConnectionStringFromForm()
    {
        var settings = new AppSettings
        {
            DbServer = _dbServerTextBox.Text.Trim(),
            DbDatabase = _dbDatabaseTextBox.Text.Trim(),
            DbUseWindowsAuth = _dbWindowsAuthCheckBox.Checked,
            DbUsername = _dbUsernameTextBox.Text.Trim(),
        };
        return SqlServerLeadRepository.BuildConnectionString(settings, _dbPasswordTextBox.Text);
    }

    private void SetDbStatus(string message, bool isError)
    {
        _dbStatusLabel.Text = message;
        _dbStatusLabel.ForeColor = isError ? Theme.Danger : Theme.Success;
    }

    private async void OnSendTestEmailClick(object? sender, EventArgs e)
    {
        var validationError = ValidateSmtpFields(out var smtpConfig);
        if (validationError is not null)
        {
            SetEmailStatus(validationError, isError: true);
            return;
        }

        _sendTestEmailButton.Enabled = false;
        SetEmailStatus("Sending a test email...", isError: false);
        Cursor = Cursors.WaitCursor;

        try
        {
            await _emailSenderService.SendTestEmailAsync(smtpConfig!, CancellationToken.None);
            SetEmailStatus($"Test email sent to {smtpConfig!.FromEmail}. Check your inbox.", isError: false);
        }
        catch (Exception ex)
        {
            SetEmailStatus(ex.Message, isError: true);
        }
        finally
        {
            Cursor = Cursors.Default;
            _sendTestEmailButton.Enabled = true;
        }
    }

    private string? ValidateSmtpFields(out SmtpConfig? smtpConfig)
    {
        smtpConfig = null;

        var host = _smtpHostTextBox.Text.Trim();
        var fromEmail = _smtpUsernameTextBox.Text.Trim();

        if (host.Length == 0 || fromEmail.Length == 0)
        {
            return "Enter an SMTP host and username first.";
        }

        if (!int.TryParse(_smtpPortTextBox.Text.Trim(), out var port) || port is <= 0 or > 65535)
        {
            return "Enter a valid SMTP port (e.g. 587).";
        }

        smtpConfig = new SmtpConfig
        {
            Host = host,
            Port = port,
            UseSsl = _smtpUseSslCheckBox.Checked,
            Username = fromEmail,
            Password = _smtpPasswordTextBox.Text,
            FromEmail = fromEmail,
            FromName = string.IsNullOrWhiteSpace(_smtpFromNameTextBox.Text) ? fromEmail : _smtpFromNameTextBox.Text.Trim(),
        };
        return null;
    }

    private void SetEmailStatus(string message, bool isError)
    {
        _emailStatusLabel.Text = message;
        _emailStatusLabel.ForeColor = isError ? Theme.Danger : Theme.Success;
    }

    private void OnSaveClick(object? sender, EventArgs e)
    {
        var key = _apiKeyTextBox.Text.Trim();
        if (key.Length == 0)
        {
            MessageBox.Show(this, "Enter a Google API key, or click Cancel.", "API key required", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!int.TryParse(_smtpPortTextBox.Text.Trim(), out var smtpPort) || smtpPort <= 0)
        {
            smtpPort = 587;
        }

        _settingsService.SaveApiKey(key);

        var settings = _settingsService.Settings;
        settings.DbServer = _dbServerTextBox.Text.Trim();
        settings.DbDatabase = _dbDatabaseTextBox.Text.Trim();
        settings.DbUseWindowsAuth = _dbWindowsAuthCheckBox.Checked;
        settings.DbUsername = _dbUsernameTextBox.Text.Trim();
        settings.OpenAiModel = string.IsNullOrWhiteSpace(_openAiModelTextBox.Text) ? "gpt-5-mini" : _openAiModelTextBox.Text.Trim();
        settings.SmtpHost = _smtpHostTextBox.Text.Trim();
        settings.SmtpPort = smtpPort;
        settings.SmtpUseSsl = _smtpUseSslCheckBox.Checked;
        settings.SmtpUsername = _smtpUsernameTextBox.Text.Trim();
        settings.SmtpFromEmail = _smtpUsernameTextBox.Text.Trim();
        settings.SmtpFromName = _smtpFromNameTextBox.Text.Trim();
        _settingsService.SaveSettings(settings);

        if (!_dbWindowsAuthCheckBox.Checked && _dbPasswordTextBox.Text.Length > 0)
        {
            _settingsService.SaveDbPassword(_dbPasswordTextBox.Text);
        }

        if (_openAiKeyTextBox.Text.Length > 0)
        {
            _settingsService.SaveOpenAiApiKey(_openAiKeyTextBox.Text.Trim());
        }

        if (_smtpPasswordTextBox.Text.Length > 0)
        {
            _settingsService.SaveSmtpPassword(_smtpPasswordTextBox.Text);
        }

        DialogResult = DialogResult.OK;
        Close();
    }

    private static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
            // If the OS can't launch a browser, silently ignore rather than crash the dialog.
        }
    }
}
