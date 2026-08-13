using System.Diagnostics;
using LeadFinder.App.Theming;
using LeadFinder.Core.Configuration;
using LeadFinder.Core.Services;

namespace LeadFinder.App.Forms;

/// <summary>
/// Lets the user configure the Google API key (Places + Geocoding) and, optionally, the local
/// SQL Server connection used by "Save to DB". The API key and DB password are encrypted via
/// <see cref="ISettingsService"/>; everything else is saved in plain settings.json.
/// </summary>
public sealed class SettingsForm : Form
{
    private const string CredentialsUrl = "https://console.cloud.google.com/apis/credentials";

    private readonly ISettingsService _settingsService;
    private readonly ILeadRepository _leadRepository;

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

    private readonly Button _saveButton;
    private readonly Button _cancelButton;

    public SettingsForm(ISettingsService settingsService, ILeadRepository leadRepository)
    {
        _settingsService = settingsService;
        _leadRepository = leadRepository;

        Text = "Settings";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(460, 430);
        BackColor = Theme.Surface;
        Font = Theme.FontBase;
        ShowIcon = false;

        var tabs = new TabControl
        {
            Location = new Point(16, 16),
            Size = new Size(428, 336),
            Font = Theme.FontBase,
        };

        var apiTab = new TabPage("Google API") { BackColor = Theme.Surface, Padding = new Padding(16) };
        var dbTab = new TabPage("Database") { BackColor = Theme.Surface, Padding = new Padding(16) };
        tabs.TabPages.Add(apiTab);
        tabs.TabPages.Add(dbTab);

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
        _getKeyLink.LinkClicked += (_, _) => OpenUrl(CredentialsUrl);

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

        // ---------------- Shared Save / Cancel ----------------

        _cancelButton = new Button { Text = "Cancel", Width = 100, Location = new Point(336, 368) };
        Theme.StyleSecondaryButton(_cancelButton);
        _cancelButton.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        _saveButton = new Button { Text = "Save", Width = 100, Location = new Point(226, 368) };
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

    private void OnSaveClick(object? sender, EventArgs e)
    {
        var key = _apiKeyTextBox.Text.Trim();
        if (key.Length == 0)
        {
            MessageBox.Show(this, "Enter a Google API key, or click Cancel.", "API key required", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _settingsService.SaveApiKey(key);

        var settings = _settingsService.Settings;
        settings.DbServer = _dbServerTextBox.Text.Trim();
        settings.DbDatabase = _dbDatabaseTextBox.Text.Trim();
        settings.DbUseWindowsAuth = _dbWindowsAuthCheckBox.Checked;
        settings.DbUsername = _dbUsernameTextBox.Text.Trim();
        _settingsService.SaveSettings(settings);

        if (!_dbWindowsAuthCheckBox.Checked && _dbPasswordTextBox.Text.Length > 0)
        {
            _settingsService.SaveDbPassword(_dbPasswordTextBox.Text);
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
