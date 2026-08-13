using LeadFinder.App.Theming;
using LeadFinder.Core.Exceptions;
using LeadFinder.Core.Models;
using LeadFinder.Core.Services;

namespace LeadFinder.App.Forms;

/// <summary>
/// Shows one generated email the way it will actually read to the recipient — a white "page"
/// with generous margins, a bold subject line, and a proportional-font body — instead of the
/// compact monospace box used while just browsing the list. The subject and body stay fully
/// editable; whatever's in the boxes when this dialog closes is what the caller should keep
/// (see <see cref="Subject"/>/<see cref="Body"/>). A "Send This Email" button here lets the
/// user send straight from the preview instead of closing first — <see cref="SendResult"/>
/// reports what happened ("Sent", "Send failed: ...", or null if never attempted) so the
/// caller can reflect it on the underlying row's status.
/// </summary>
public sealed class EmailPreviewDialog : Form
{
    private readonly Lead _lead;
    private readonly IEmailSenderService _emailSenderService;
    private readonly ISettingsService _settingsService;

    private readonly TextBox _subjectTextBox;
    private readonly TextBox _bodyTextBox;
    private readonly Label _statusLabel;
    private readonly Button _sendButton;
    private readonly Button _closeButton;

    private bool _isSending;

    public string Subject => _subjectTextBox.Text;

    public string Body => _bodyTextBox.Text;

    /// <summary>Null if the user never clicked Send; otherwise "Sent" or "Send failed: ...".</summary>
    public string? SendResult { get; private set; }

    public EmailPreviewDialog(Lead lead, string subject, string body, IEmailSenderService emailSenderService, ISettingsService settingsService)
    {
        _lead = lead;
        _emailSenderService = emailSenderService;
        _settingsService = settingsService;

        Text = $"Preview — {lead.Name}";
        FormBorderStyle = FormBorderStyle.Sizable;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(760, 720);
        MinimumSize = new Size(600, 480);
        BackColor = Theme.Background;
        Font = Theme.FontBase;
        ShowIcon = false;
        MaximizeBox = true;
        MinimizeBox = false;

        // ---------------- Top: recipient context ----------------

        var infoPanel = new Panel { Dock = DockStyle.Top, Height = 40 };
        var infoLabel = new Label
        {
            Text = $"To: {(string.IsNullOrWhiteSpace(lead.Email) ? "(no email)" : lead.Email)}    •    {lead.Category}",
            Font = Theme.FontSmall,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(24, 12),
        };
        infoPanel.Controls.Add(infoLabel);

        // ---------------- Bottom: send action + status ----------------

        var bottomPanel = new Panel { Dock = DockStyle.Bottom, Height = 56, BackColor = Theme.Surface, Padding = new Padding(24, 0, 24, 0) };
        var bottomBorder = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Theme.Border };
        bottomPanel.Controls.Add(bottomBorder);

        _statusLabel = new Label
        {
            Text = "Edits here are kept automatically when you close this window.",
            Font = Theme.FontSmall,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            MaximumSize = new Size(420, 0),
            Location = new Point(24, 19),
        };

        _closeButton = new Button { Text = "Close", Width = 100, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        Theme.StyleSecondaryButton(_closeButton);

        _sendButton = new Button { Text = "Send This Email", Width = 150, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        Theme.StylePrimaryButton(_sendButton);

        void PositionBottomButtons()
        {
            _closeButton.Location = new Point(bottomPanel.Width - _closeButton.Width - 24, 13);
            _sendButton.Location = new Point(_closeButton.Location.X - _sendButton.Width - 12, 13);
        }
        PositionBottomButtons();
        bottomPanel.Resize += (_, _) => PositionBottomButtons();

        bottomPanel.Controls.Add(_statusLabel);
        bottomPanel.Controls.Add(_sendButton);
        bottomPanel.Controls.Add(_closeButton);

        // ---------------- Middle: the "page" ----------------
        // pageOuter gives the white page breathing room from the dialog's own edges; pagePanel's
        // own Padding creates the actual letter-style margins around the subject and body — both
        // of these work correctly here because every child below is Dock-based, not Location-based
        // (Padding is silently ignored for Location-based children — the exact bug this whole pass
        // is fixing elsewhere in SendProposalsForm.cs).

        var pageOuter = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background, Padding = new Padding(24) };
        var pagePanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(56, 32, 56, 32),
        };
        pageOuter.Controls.Add(pagePanel);

        var subjectLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 20,
            Text = "Subject",
            Font = Theme.FontLabel,
            ForeColor = Theme.TextSecondary,
        };

        _subjectTextBox = new TextBox
        {
            Dock = DockStyle.Top,
            Font = new Font(Theme.FontBase.FontFamily, 12f, FontStyle.Bold),
            BorderStyle = BorderStyle.None,
            Text = subject,
        };

        var spacerTop = new Panel { Dock = DockStyle.Top, Height = 12 };
        var divider = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Theme.Border };
        var spacerBottom = new Panel { Dock = DockStyle.Top, Height = 18 };

        _bodyTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            AcceptsReturn = true,
            AcceptsTab = true,
            BorderStyle = BorderStyle.None,
            BackColor = Color.White,
            ForeColor = Theme.TextPrimary,
            Font = new Font("Segoe UI", 10.5f, FontStyle.Regular),
            Text = body,
        };

        // Reverse-add-order dock rule: Fill (_bodyTextBox) added first so it's processed last
        // and receives whatever space remains after the fixed-size Top siblings above it.
        pagePanel.Controls.Add(_bodyTextBox);
        pagePanel.Controls.Add(spacerBottom);
        pagePanel.Controls.Add(divider);
        pagePanel.Controls.Add(spacerTop);
        pagePanel.Controls.Add(_subjectTextBox);
        pagePanel.Controls.Add(subjectLabel);

        // Same rule at the form level: pageOuter (Fill) added first.
        Controls.Add(pageOuter);
        Controls.Add(bottomPanel);
        Controls.Add(infoPanel);

        CancelButton = _closeButton;

        _sendButton.Click += OnSendClick;
        _closeButton.Click += (_, _) => Close();
        FormClosing += (_, args) =>
        {
            if (_isSending)
            {
                args.Cancel = true;
            }
        };
    }

    private async void OnSendClick(object? sender, EventArgs e)
    {
        if (_isSending)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(_bodyTextBox.Text))
        {
            MessageBox.Show(this, "There's no email content to send yet.", "Nothing to send", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var validationError = ValidateSmtp(out var smtpConfig);
        if (validationError is not null)
        {
            MessageBox.Show(this, validationError, "Email settings required", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var confirm = MessageBox.Show(
            this,
            $"Send this email to {_lead.Name} ({_lead.Email}) now?",
            "Confirm send",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes)
        {
            return;
        }

        _isSending = true;
        _sendButton.Enabled = false;
        _closeButton.Enabled = false;
        _subjectTextBox.Enabled = false;
        _bodyTextBox.Enabled = false;
        SetStatus("Sending...", isError: false);

        try
        {
            var html = ProposalMarkdownRenderer.ToHtmlEmail(_bodyTextBox.Text);
            await _emailSenderService.SendAsync(_lead.Email, _lead.Name, _subjectTextBox.Text, html, smtpConfig!, CancellationToken.None);
            SendResult = "Sent";
            SetStatus("Sent — you can close this window.", isError: false);
        }
        catch (LeadFinderException ex)
        {
            SendResult = $"Send failed: {ex.Message}";
            SetStatus(ex.Message, isError: true);
        }
        catch (Exception ex)
        {
            SendResult = $"Send failed: {ex.Message}";
            SetStatus(ex.Message, isError: true);
        }
        finally
        {
            _isSending = false;
            _closeButton.Enabled = true;
            _subjectTextBox.Enabled = true;
            _bodyTextBox.Enabled = true;
            _sendButton.Enabled = SendResult != "Sent";
        }
    }

    private void SetStatus(string message, bool isError)
    {
        _statusLabel.Text = message;
        _statusLabel.ForeColor = isError ? Theme.Danger : Theme.Success;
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
}
