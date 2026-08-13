using System.ComponentModel;
using LeadFinder.App.Theming;
using LeadFinder.Core.Exceptions;
using LeadFinder.Core.Models;
using LeadFinder.Core.Services;

namespace LeadFinder.App.Forms;

/// <summary>
/// Two-phase "Send Proposal" workflow:
///   1) Generate — writes an email for every selected lead via <see cref="IProposalService"/>
///      (nothing is emailed yet). Already-generated or already-sent rows are left alone, so this
///      can be safely re-run to resume after a cancel or retry only the ones that failed.
///   2) Review &amp; send — click any row to open <see cref="EmailPreviewDialog"/>, a full,
///      letter-styled view of that business's email with the subject and body still fully
///      editable. That dialog can send the single email directly; back here, **Send All
///      Remaining** sends everything that's been generated and not yet sent in one go, with a
///      confirmation prompt first.
/// The optional field at the top applies to every business when generating; left blank, the
/// writer simply won't mention anything extra.
/// </summary>
public sealed class SendProposalsForm : Form
{
    private readonly IProposalService _proposalService;
    private readonly IEmailSenderService _emailSenderService;
    private readonly ISettingsService _settingsService;
    private readonly BindingList<ProposalSendRow> _rows;

    private readonly TextBox _additionalNotesTextBox;

    private readonly DataGridView _progressGrid;

    private readonly Label _summaryLabel;
    private readonly ProgressBar _progressBar;
    private readonly Button _generateButton;
    private readonly Button _sendAllButton;
    private readonly Button _closeButton;

    private CancellationTokenSource? _cts;
    private bool _isBusy;

    public SendProposalsForm(
        IReadOnlyList<Lead> leads,
        IProposalService proposalService,
        IEmailSenderService emailSenderService,
        ISettingsService settingsService)
    {
        _proposalService = proposalService;
        _emailSenderService = emailSenderService;
        _settingsService = settingsService;
        _rows = new BindingList<ProposalSendRow>(leads.Select(lead => new ProposalSendRow { Lead = lead }).ToList());

        Text = "Send Proposal Emails";
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(900, 640);
        MinimumSize = new Size(760, 480);
        BackColor = Theme.Background;
        Font = Theme.FontBase;
        ShowIcon = false;

        // ---------------- Top: optional batch-level details ----------------
        // NOTE: Panel.Padding has NO effect on children positioned with an explicit Location —
        // it's only honored for Dock/Anchor-fill layout. Every control below is placed with
        // Location, so the intended 24px/16px margin is baked directly into each Point instead
        // of relying on topPanel.Padding (which would silently do nothing and leave everything
        // flush against the top-left corner — the actual cause of the earlier misalignment).

        var topPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 170,
            BackColor = Theme.Surface,
        };
        var topBorder = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Theme.Border };
        topPanel.Controls.Add(topBorder);

        var headerLabel = new Label
        {
            Text = $"Generate and review a personalized email for {_rows.Count} business{(_rows.Count == 1 ? string.Empty : "es")}",
            Font = Theme.FontHeading,
            ForeColor = Theme.TextPrimary,
            AutoSize = true,
            Location = new Point(24, 16),
        };

        var subtitleLabel = new Label
        {
            Text = "Generate writes each email but sends nothing. Click any row below to preview and edit it in\n" +
                   "full, and send it from there — or send everything at once with the button below.",
            Font = Theme.FontSmall,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(24, 46),
        };

        _additionalNotesTextBox = new TextBox { Width = 800, Location = new Point(0, 20) };
        Theme.StyleTextBox(_additionalNotesTextBox);
        _additionalNotesTextBox.PlaceholderText = "Anything else the writer should know about this batch (optional)";
        topPanel.Controls.Add(CreateLabeledField("Additional notes (optional)", _additionalNotesTextBox, 800, 84, x: 24));

        // ---------------- Middle: per-lead grid — click a row to preview/edit/send it ----------------

        var gridPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Background,
            Padding = new Padding(24, 12, 24, 12),
        };

        _progressGrid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        };
        Theme.StyleGrid(_progressGrid);
        _progressGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Business", HeaderText = "Business Name", DataPropertyName = nameof(ProposalSendRow.BusinessName), FillWeight = 160 });
        _progressGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Category", HeaderText = "Category", DataPropertyName = nameof(ProposalSendRow.Category), FillWeight = 110 });
        _progressGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Email", HeaderText = "Email", DataPropertyName = nameof(ProposalSendRow.Email), FillWeight = 150 });
        _progressGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status", HeaderText = "Status", DataPropertyName = nameof(ProposalSendRow.Status), FillWeight = 220 });
        _progressGrid.DataSource = _rows;
        _progressGrid.CellClick += OnGridCellClick;

        gridPanel.Controls.Add(_progressGrid);

        // ---------------- Bottom: summary + batch actions ----------------
        // Same Location-ignores-Padding note as topPanel: _summaryLabel/_progressBar below bake
        // in the 24px left margin directly rather than relying on bottomPanel.Padding. The three
        // buttons already did this correctly (the "- 24" in PositionBottomButtons), which is why
        // only the label/progress-bar side looked off.

        var bottomPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 60,
            BackColor = Theme.Surface,
        };
        var bottomBorder = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Theme.Border };
        bottomPanel.Controls.Add(bottomBorder);

        _summaryLabel = new Label
        {
            Text = string.Empty,
            Font = Theme.FontBase,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(24, 19),
        };

        _progressBar = new ProgressBar
        {
            Style = ProgressBarStyle.Marquee,
            MarqueeAnimationSpeed = 30,
            Width = 120,
            Height = 8,
            Visible = false,
            Location = new Point(304, 23),
        };

        _closeButton = new Button { Text = "Close", Width = 100, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        Theme.StyleSecondaryButton(_closeButton);

        _sendAllButton = new Button { Text = "Send All Remaining", Width = 160, Anchor = AnchorStyles.Top | AnchorStyles.Right, Enabled = false };
        Theme.StyleSecondaryButton(_sendAllButton);

        _generateButton = new Button { Text = "Generate Proposals", Width = 150, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        Theme.StylePrimaryButton(_generateButton);

        void PositionBottomButtons()
        {
            _closeButton.Location = new Point(bottomPanel.Width - _closeButton.Width - 24, 13);
            _sendAllButton.Location = new Point(_closeButton.Location.X - _sendAllButton.Width - 12, 13);
            _generateButton.Location = new Point(_sendAllButton.Location.X - _generateButton.Width - 12, 13);
        }
        PositionBottomButtons();
        bottomPanel.Resize += (_, _) => PositionBottomButtons();

        bottomPanel.Controls.Add(_summaryLabel);
        bottomPanel.Controls.Add(_progressBar);
        bottomPanel.Controls.Add(_generateButton);
        bottomPanel.Controls.Add(_sendAllButton);
        bottomPanel.Controls.Add(_closeButton);

        topPanel.Controls.Add(headerLabel);
        topPanel.Controls.Add(subtitleLabel);

        // Reverse-add-order dock rule: Fill (gridPanel) added first so it's processed last and
        // receives whatever height remains after topPanel/bottomPanel.
        Controls.Add(gridPanel);
        Controls.Add(bottomPanel);
        Controls.Add(topPanel);

        CancelButton = _closeButton;

        _generateButton.Click += OnGenerateClick;
        _sendAllButton.Click += OnSendAllClick;
        _closeButton.Click += (_, _) => Close();
        FormClosing += (_, args) =>
        {
            if (_isBusy)
            {
                // Force the user through Cancel first rather than abandoning a batch mid-flight.
                args.Cancel = true;
            }
        };

        UpdateSummary();
        RefreshButtonStates();
    }

    private static Panel CreateLabeledField(string labelText, Control control, int width, int y, int x = 0)
    {
        var panel = new Panel { Location = new Point(x, y), Width = width, Height = 50 };
        var label = new Label
        {
            Text = labelText,
            Font = Theme.FontLabel,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(0, 0),
        };
        control.Location = new Point(0, 20);
        panel.Controls.Add(label);
        panel.Controls.Add(control);
        return panel;
    }

    // ---------------- Phase 1: generate (writes emails, sends nothing) ----------------

    private async void OnGenerateClick(object? sender, EventArgs e)
    {
        if (_isBusy)
        {
            _cts?.Cancel();
            return;
        }

        var validationError = ValidateOpenAi(out var apiKey, out var model);
        if (validationError is not null)
        {
            MessageBox.Show(this, validationError, "OpenAI API key required", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var batchOptions = new ProposalBatchOptions
        {
            AdditionalNotes = _additionalNotesTextBox.Text.Trim(),
        };

        _isBusy = true;
        _cts = new CancellationTokenSource();
        _additionalNotesTextBox.Enabled = false;
        _generateButton.Text = "Cancel";
        _sendAllButton.Enabled = false;
        _closeButton.Enabled = false;
        _progressBar.Visible = true;

        for (var i = 0; i < _rows.Count; i++)
        {
            if (_cts.Token.IsCancellationRequested)
            {
                break;
            }

            var row = _rows[i];
            if (!NeedsGeneration(row))
            {
                continue; // already generated (or sent) — leave it alone so re-running only fills gaps
            }

            row.Status = "Generating...";
            SelectRowForLiveView(i);

            try
            {
                var context = ProposalContext.FromLead(row.Lead, batchOptions);
                var raw = await _proposalService.GenerateProposalAsync(context, apiKey!, model!, _cts.Token);
                var (subject, body) = SplitSubjectAndBody(raw, row.BusinessName);
                row.Subject = subject;
                row.Body = body;
                row.Status = "Generated";
            }
            catch (OperationCanceledException)
            {
                row.Status = "Canceled";
            }
            catch (LeadFinderException ex)
            {
                row.Status = $"Generation failed: {ex.Message}";
            }
            catch (Exception ex)
            {
                row.Status = $"Generation failed: {ex.Message}";
            }

            UpdateSummary();
        }

        _isBusy = false;
        _cts?.Dispose();
        _cts = null;
        _additionalNotesTextBox.Enabled = true;
        _generateButton.Text = "Generate Proposals";
        _closeButton.Enabled = true;
        _progressBar.Visible = false;
        UpdateSummary();
        RefreshButtonStates();
    }

    private void SelectRowForLiveView(int index)
    {
        if (index < 0 || index >= _progressGrid.Rows.Count)
        {
            return;
        }
        _progressGrid.ClearSelection();
        _progressGrid.CurrentCell = _progressGrid.Rows[index].Cells[0];
        _progressGrid.Rows[index].Selected = true;
    }

    private string? ValidateOpenAi(out string? apiKey, out string? model)
    {
        model = _settingsService.Settings.OpenAiModel;
        apiKey = _settingsService.GetOpenAiApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return "Add an OpenAI API key in Settings > Proposals & Email before generating proposals.";
        }
        return null;
    }

    /// <summary>
    /// The prompt instructs the model to start its response with a literal "Subject: ..."
    /// line before the email body. This pulls that line out into a real, editable subject
    /// (so it isn't duplicated inside the body text) and falls back to a generic subject
    /// if the model didn't follow the format for some reason.
    /// </summary>
    private static (string Subject, string Body) SplitSubjectAndBody(string raw, string businessName)
    {
        var fallbackSubject = $"A quick idea for {businessName}";
        var text = raw.TrimStart();
        const string marker = "Subject:";
        if (text.StartsWith(marker, StringComparison.OrdinalIgnoreCase))
        {
            var newlineIndex = text.IndexOfAny(new[] { '\r', '\n' });
            if (newlineIndex > marker.Length)
            {
                var subjectLine = text[marker.Length..newlineIndex].Trim();
                var rest = text[newlineIndex..].TrimStart('\r', '\n').TrimStart();
                if (subjectLine.Length > 0)
                {
                    return (subjectLine, rest);
                }
            }
        }
        return (fallbackSubject, raw.Trim());
    }

    // ---------------- Phase 2: review, edit, and send (via EmailPreviewDialog) ----------------

    private void OnGridCellClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (_isBusy || e.RowIndex < 0 || e.RowIndex >= _rows.Count)
        {
            return; // ignore header-row clicks, and don't pop a dialog over an in-progress batch
        }

        var row = _rows[e.RowIndex];
        using var dialog = new EmailPreviewDialog(row.Lead, row.Subject, row.Body, _emailSenderService, _settingsService);
        dialog.ShowDialog(this);

        row.Subject = dialog.Subject;
        row.Body = dialog.Body;
        if (dialog.SendResult is not null)
        {
            row.Status = dialog.SendResult;
        }
        UpdateSummary();
        RefreshButtonStates();
    }

    private async void OnSendAllClick(object? sender, EventArgs e)
    {
        if (_isBusy)
        {
            _cts?.Cancel();
            return;
        }

        var validationError = ValidateSmtp(out var smtpConfig);
        if (validationError is not null)
        {
            MessageBox.Show(this, validationError, "Email settings required", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var targets = _rows.Where(r => IsSendEligible(r) && r.Status != "Sent").ToList();
        if (targets.Count == 0)
        {
            MessageBox.Show(this, "Nothing is ready to send yet — generate proposals first.", "Nothing to send", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var confirm = MessageBox.Show(
            this,
            $"Send {targets.Count} proposal email{(targets.Count == 1 ? string.Empty : "s")} now? This cannot be undone.",
            "Confirm send",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes)
        {
            return;
        }

        _isBusy = true;
        _cts = new CancellationTokenSource();
        _additionalNotesTextBox.Enabled = false;
        _generateButton.Enabled = false;
        _sendAllButton.Text = "Cancel";
        _closeButton.Enabled = false;
        _progressBar.Visible = true;

        foreach (var row in targets)
        {
            if (_cts.Token.IsCancellationRequested)
            {
                break;
            }

            var index = _rows.IndexOf(row);
            row.Status = "Sending...";
            SelectRowForLiveView(index);

            try
            {
                var html = ProposalMarkdownRenderer.ToHtmlEmail(row.Body);
                await _emailSenderService.SendAsync(row.Email, row.BusinessName, row.Subject, html, smtpConfig!, _cts.Token);
                row.Status = "Sent";
            }
            catch (OperationCanceledException)
            {
                row.Status = "Canceled";
            }
            catch (LeadFinderException ex)
            {
                row.Status = $"Send failed: {ex.Message}";
            }
            catch (Exception ex)
            {
                row.Status = $"Send failed: {ex.Message}";
            }

            UpdateSummary();
        }

        _isBusy = false;
        _cts?.Dispose();
        _cts = null;
        _additionalNotesTextBox.Enabled = true;
        _sendAllButton.Text = "Send All Remaining";
        _closeButton.Enabled = true;
        _progressBar.Visible = false;
        UpdateSummary();
        RefreshButtonStates();
    }

    private string? ValidateSmtp(out SmtpConfig? smtpConfig)
    {
        smtpConfig = null;
        var settings = _settingsService.Settings;
        if (string.IsNullOrWhiteSpace(settings.SmtpHost) || string.IsNullOrWhiteSpace(settings.SmtpUsername))
        {
            return "Set up your SMTP email account in Settings > Proposals & Email before sending proposals.";
        }

        var smtpPassword = _settingsService.GetSmtpPassword();
        if (string.IsNullOrWhiteSpace(smtpPassword))
        {
            return "Add your SMTP password in Settings > Proposals & Email before sending proposals.";
        }

        smtpConfig = new SmtpConfig
        {
            Host = settings.SmtpHost,
            Port = settings.SmtpPort,
            UseSsl = settings.SmtpUseSsl,
            Username = settings.SmtpUsername,
            Password = smtpPassword,
            FromEmail = string.IsNullOrWhiteSpace(settings.SmtpFromEmail) ? settings.SmtpUsername : settings.SmtpFromEmail,
            FromName = string.IsNullOrWhiteSpace(settings.SmtpFromName) ? settings.SmtpUsername : settings.SmtpFromName,
        };
        return null;
    }

    // ---------------- Shared status helpers ----------------

    private static bool NeedsGeneration(ProposalSendRow row) =>
        row.Status is "Pending" or "Canceled" || row.Status.StartsWith("Generation failed");

    private static bool IsSendEligible(ProposalSendRow row) =>
        !string.IsNullOrWhiteSpace(row.Body) && row.Status is not ("Generating..." or "Sending...");

    private bool HasPendingGeneration() => _rows.Any(NeedsGeneration);

    private bool HasReadyToSend() => _rows.Any(r => IsSendEligible(r) && r.Status != "Sent");

    private void RefreshButtonStates()
    {
        if (_isBusy)
        {
            return; // an operation is actively toggling these; don't fight it
        }
        _generateButton.Enabled = HasPendingGeneration();
        _sendAllButton.Enabled = HasReadyToSend();
    }

    private void UpdateSummary()
    {
        var ready = _rows.Count(r => r.Status == "Generated");
        var sent = _rows.Count(r => r.Status == "Sent");
        var failed = _rows.Count(r => r.Status.StartsWith("Generation failed") || r.Status.StartsWith("Send failed"));
        var pending = _rows.Count(r => r.Status is "Pending" or "Canceled");
        _summaryLabel.Text = $"Ready to send: {ready}    Sent: {sent}    Failed: {failed}    Pending: {pending}    Total: {_rows.Count}";
    }

    private sealed class ProposalSendRow : INotifyPropertyChanged
    {
        public required Lead Lead { get; init; }

        public string BusinessName => Lead.Name;

        public string Category => Lead.Category;

        public string Email => Lead.Email;

        public string Subject { get; set; } = string.Empty;

        public string Body { get; set; } = string.Empty;

        private string _status = "Pending";

        public string Status
        {
            get => _status;
            set
            {
                if (_status == value)
                {
                    return;
                }
                _status = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Status)));
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
