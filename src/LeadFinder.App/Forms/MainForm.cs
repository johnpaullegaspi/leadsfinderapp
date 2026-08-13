using System.Diagnostics;
using LeadFinder.App.Theming;
using LeadFinder.Core.Exceptions;
using LeadFinder.Core.Models;
using LeadFinder.Core.Services;

namespace LeadFinder.App.Forms;

/// <summary>
/// The main window: a search bar for finding businesses, a results grid, Excel export,
/// and saving results to SQL Server. UI construction lives in MainForm.Layout.cs; this
/// file holds state and event handling.
/// </summary>
public partial class MainForm : Form
{
    private readonly IGeocodingService _geocodingService;
    private readonly IPlacesService _placesService;
    private readonly IEmailDiscoveryService _emailDiscoveryService;
    private readonly IExcelExportService _excelExportService;
    private readonly ISettingsService _settingsService;
    private readonly ILeadRepository _leadRepository;

    private List<Lead> _leads = new();
    private SearchCriteria? _lastCriteria;
    private CancellationTokenSource? _searchCts;

    public MainForm(
        IGeocodingService geocodingService,
        IPlacesService placesService,
        IEmailDiscoveryService emailDiscoveryService,
        IExcelExportService excelExportService,
        ISettingsService settingsService,
        ILeadRepository leadRepository)
    {
        _geocodingService = geocodingService;
        _placesService = placesService;
        _emailDiscoveryService = emailDiscoveryService;
        _excelExportService = excelExportService;
        _settingsService = settingsService;
        _leadRepository = leadRepository;

        BuildLayout();
        WireEvents();
        ApplySavedDefaults();
    }

    private void WireEvents()
    {
        Load += (_, _) => RefreshApiKeyWarning();
        _settingsButton.Click += OnSettingsClick;
        _searchButton.Click += OnSearchClick;
        _cancelButton.Click += (_, _) => _searchCts?.Cancel();
        _exportButton.Click += OnExportClick;
        _saveToDbButton.Click += OnSaveToDbClick;
        _resultsGrid.CellContentClick += OnGridCellContentClick;
    }

    private void ApplySavedDefaults()
    {
        var settings = _settingsService.Settings;
        if (!string.IsNullOrWhiteSpace(settings.DefaultLocation))
        {
            _locationTextBox.Text = settings.DefaultLocation;
        }
        _radiusNumeric.Value = (decimal)Math.Clamp(settings.DefaultRadius, 1, 50);
        _unitCombo.SelectedIndex = settings.DefaultUnitIsMiles ? 0 : 1;
    }

    private void RefreshApiKeyWarning()
    {
        if (string.IsNullOrWhiteSpace(_settingsService.GetApiKey()))
        {
            SetStatus("No Google API key configured yet — click Settings to add one.", isWarning: true);
        }
    }

    private void OnSettingsClick(object? sender, EventArgs e)
    {
        using var dialog = new SettingsForm(_settingsService, _leadRepository);
        dialog.ShowDialog(this);
        RefreshApiKeyWarning();
    }

    private async void OnSearchClick(object? sender, EventArgs e)
    {
        var validation = ValidateInputs(out var criteria);
        if (validation is not null)
        {
            MessageBox.Show(this, validation, "Check your search", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var apiKey = _settingsService.GetApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            MessageBox.Show(
                this,
                "You need a Google API key before searching. Click Settings to add one.",
                "API key required",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        SetSearchingState(true);
        _searchCts = new CancellationTokenSource();
        var progress = new Progress<string>(message => SetStatus(message, isWarning: false));

        try
        {
            var center = await _geocodingService.GeocodeAsync(criteria!.Location, apiKey, _searchCts.Token);
            var leads = await _placesService.SearchMultipleAsync(
                criteria.Keywords, center, criteria.RadiusInMeters, criteria.MaxResults, apiKey, progress, _searchCts.Token);

            if (criteria.DiscoverEmails && leads.Count > 0)
            {
                await _emailDiscoveryService.DiscoverEmailsAsync(leads, progress, _searchCts.Token);
            }

            _leads = leads;
            _lastCriteria = criteria;
            BindResults();

            SetStatus(
                leads.Count == 0
                    ? "No businesses found. Try a larger radius or a different industry."
                    : $"Found {leads.Count} business{(leads.Count == 1 ? string.Empty : "es")}.",
                isWarning: false);

            SaveLocationDefaults(criteria);
        }
        catch (OperationCanceledException)
        {
            SetStatus("Search canceled.", isWarning: false);
        }
        catch (LeadFinderException ex)
        {
            SetStatus(ex.Message, isWarning: true);
            MessageBox.Show(this, ex.Message, "Search problem", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            SetStatus("An unexpected error occurred.", isWarning: true);
            MessageBox.Show(this, ex.Message, "Unexpected error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _searchCts?.Dispose();
            _searchCts = null;
            SetSearchingState(false);
        }
    }

    private void SaveLocationDefaults(SearchCriteria criteria)
    {
        var settings = _settingsService.Settings;
        settings.DefaultLocation = criteria.Location;
        settings.DefaultRadius = criteria.Radius;
        settings.DefaultUnitIsMiles = criteria.Unit == DistanceUnit.Miles;
        _settingsService.SaveSettings(settings);
    }

    private async void OnExportClick(object? sender, EventArgs e)
    {
        if (_leads.Count == 0 || _lastCriteria is null)
        {
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "Excel Workbook (*.xlsx)|*.xlsx",
            FileName = BuildDefaultFileName(_lastCriteria),
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        _exportButton.Enabled = false;
        Cursor = Cursors.WaitCursor;
        try
        {
            await _excelExportService.ExportAsync(_leads, _lastCriteria, dialog.FileName, CancellationToken.None);
            SetStatus($"Saved {_leads.Count} leads to {dialog.FileName}", isWarning: false);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not save the file: {ex.Message}", "Export failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Cursor = Cursors.Default;
            _exportButton.Enabled = true;
        }
    }

    private async void OnSaveToDbClick(object? sender, EventArgs e)
    {
        if (_leads.Count == 0)
        {
            return;
        }

        var settings = _settingsService.Settings;
        if (string.IsNullOrWhiteSpace(settings.DbServer) || string.IsNullOrWhiteSpace(settings.DbDatabase))
        {
            MessageBox.Show(
                this,
                "Set up your SQL Server connection first. Click Settings > Database.",
                "Database not configured",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        _saveToDbButton.Enabled = false;
        Cursor = Cursors.WaitCursor;
        try
        {
            var connectionString = SqlServerLeadRepository.BuildConnectionString(settings, _settingsService.GetDbPassword());
            var result = await _leadRepository.SaveNewLeadsAsync(_leads, connectionString, CancellationToken.None);

            SetStatus(
                $"Saved {result.Inserted} new lead{(result.Inserted == 1 ? string.Empty : "s")} to the database " +
                $"({result.SkippedDuplicate} already existed, {result.SkippedNoEmail} had no email).",
                isWarning: false);

            MessageBox.Show(
                this,
                $"Inserted: {result.Inserted}\nSkipped (duplicate email): {result.SkippedDuplicate}\nSkipped (no email): {result.SkippedNoEmail}",
                "Save to database",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (LeadFinderException ex)
        {
            SetStatus(ex.Message, isWarning: true);
            MessageBox.Show(this, ex.Message, "Save to database failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            SetStatus("An unexpected error occurred while saving to the database.", isWarning: true);
            MessageBox.Show(this, ex.Message, "Unexpected error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Cursor = Cursors.Default;
            _saveToDbButton.Enabled = _leads.Count > 0;
        }
    }

    private static string BuildDefaultFileName(SearchCriteria criteria)
    {
        var raw = $"Leads_{criteria.KeywordsSummary}_{criteria.Location}_{DateTime.Now:yyyyMMdd}";
        foreach (var invalidChar in Path.GetInvalidFileNameChars())
        {
            raw = raw.Replace(invalidChar, '_');
        }
        return raw.Replace(' ', '_') + ".xlsx";
    }

    private void OnGridCellContentClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || _resultsGrid.Rows[e.RowIndex].DataBoundItem is not Lead lead)
        {
            return;
        }

        var columnName = _resultsGrid.Columns[e.ColumnIndex].Name;
        string? url = columnName switch
        {
            "Website" when !string.IsNullOrWhiteSpace(lead.Website) => lead.Website,
            "Email" when !string.IsNullOrWhiteSpace(lead.Email) => $"mailto:{lead.Email}",
            _ => null,
        };

        if (url is null)
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
            // Ignore malformed URLs rather than crashing the app on a stray click.
        }
    }

    private void BindResults()
    {
        _resultsGrid.DataSource = null;
        _resultsGrid.DataSource = _leads;
        _resultCountLabel.Text = _leads.Count switch
        {
            0 => "No results yet",
            1 => "1 result",
            _ => $"{_leads.Count} results",
        };
        _exportButton.Enabled = _leads.Count > 0;
        _saveToDbButton.Enabled = _leads.Count > 0;
    }

    private void SetSearchingState(bool isSearching)
    {
        _searchButton.Enabled = !isSearching;
        _cancelButton.Enabled = isSearching;
        _progressBar.Visible = isSearching;
        _locationTextBox.Enabled = !isSearching;
        _radiusNumeric.Enabled = !isSearching;
        _unitCombo.Enabled = !isSearching;
        _industryMultiSelect.Enabled = !isSearching;
        _customKeywordTextBox.Enabled = !isSearching;
        _maxResultsCombo.Enabled = !isSearching;
        _findEmailsCheckBox.Enabled = !isSearching;
    }

    private void SetStatus(string message, bool isWarning)
    {
        _statusLabel.Text = message;
        _statusLabel.ForeColor = isWarning ? Theme.Danger : Theme.TextSecondary;
    }

    private void InitializeComponent()
    {
        SuspendLayout();
        //
        // MainForm
        //
        ClientSize = new Size(282, 253);
        Name = "MainForm";
        ResumeLayout(false);

    }

    private string? ValidateInputs(out SearchCriteria? criteria)
    {
        criteria = null;

        var location = _locationTextBox.Text.Trim();
        if (location.Length == 0)
        {
            return "Enter a location to search near, e.g. a city, address, or zip code.";
        }

        var selectedIndustries = _industryMultiSelect.SelectedIndustries;
        var keywords = selectedIndustries.Select(industry => industry.SearchKeyword).ToList();

        if (_industryMultiSelect.IsCustomChecked)
        {
            var custom = _customKeywordTextBox.Text.Trim();
            if (custom.Length > 0)
            {
                keywords.Add(custom);
            }
            else if (selectedIndustries.Count == 0)
            {
                return "Enter a custom keyword to search for, e.g. \"yoga studios\".";
            }
        }

        if (keywords.Count == 0)
        {
            return "Choose at least one industry to search for.";
        }

        var unit = _unitCombo.SelectedIndex == 0 ? DistanceUnit.Miles : DistanceUnit.Kilometers;
        var maxResults = int.Parse((string)_maxResultsCombo.SelectedItem!);

        criteria = new SearchCriteria
        {
            Location = location,
            Radius = (double)_radiusNumeric.Value,
            Unit = unit,
            Keywords = keywords,
            DiscoverEmails = _findEmailsCheckBox.Checked,
            MaxResults = maxResults,
        };
        return null;
    }
}
