using LeadFinder.App.Controls;
using LeadFinder.App.Theming;
using LeadFinder.Core.Models;

namespace LeadFinder.App.Forms;

/// <summary>
/// Pure UI construction for <see cref="MainForm"/>. Kept separate from event-handling
/// and search logic in MainForm.cs so the layout can be scanned at a glance.
/// </summary>
public partial class MainForm
{
    private Panel _headerPanel = null!;
    private Button _settingsButton = null!;

    private Panel _searchCard = null!;
    private TextBox _locationTextBox = null!;
    private NumericUpDown _radiusNumeric = null!;
    private ComboBox _unitCombo = null!;
    private IndustryMultiSelectBox _industryMultiSelect = null!;
    private TextBox _customKeywordTextBox = null!;
    private Label _customKeywordLabel = null!;
    private ComboBox _maxResultsCombo = null!;
    private CheckBox _requireEmailCheckBox = null!;
    private Button _searchButton = null!;
    private Button _cancelButton = null!;

    private Panel _statusBar = null!;
    private Label _statusLabel = null!;
    private ProgressBar _progressBar = null!;

    private Panel _resultsCard = null!;
    private DataGridView _resultsGrid = null!;

    private Panel _footerPanel = null!;
    private Label _resultCountLabel = null!;
    private Button _exportButton = null!;
    private Button _saveToDbButton = null!;
    private Button _sendProposalButton = null!;

    private void BuildLayout()
    {
        SuspendLayout();

        Text = "Lead Finder";
        BackColor = Theme.Background;
        Font = Theme.FontBase;
        MinimumSize = new Size(1080, 680);
        Size = new Size(1240, 780);
        StartPosition = FormStartPosition.CenterScreen;

        BuildHeader();
        BuildSearchCard();
        BuildFooter();
        BuildStatusBar();
        BuildResultsCard();

        // Dock order matters: last-added Fill panel consumes remaining space.
        Controls.Add(_resultsCard);
        Controls.Add(_footerPanel);
        Controls.Add(_statusBar);
        Controls.Add(_searchCard);
        Controls.Add(_headerPanel);

        ResumeLayout(true);
    }

    private void BuildHeader()
    {
        _headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 68,
            BackColor = Theme.Brand,
        };

        var titleLabel = new Label
        {
            Text = "Lead Finder",
            ForeColor = Theme.TextOnBrand,
            Font = Theme.FontHeading,
            AutoSize = true,
            Location = new Point(24, 12),
            BackColor = Color.Transparent,
        };

        var subtitleLabel = new Label
        {
            Text = "Discover small and medium business leads by industry and location",
            ForeColor = Color.FromArgb(210, 222, 235),
            Font = Theme.FontSubheading,
            AutoSize = true,
            Location = new Point(25, 40),
            BackColor = Color.Transparent,
        };

        _settingsButton = new Button
        {
            Text = "⚙  Settings",
            Size = new Size(110, 34),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.Brand,
            ForeColor = Theme.TextOnBrand,
            Font = Theme.FontButton,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false,
        };
        _settingsButton.FlatAppearance.BorderColor = Color.FromArgb(90, 120, 150);
        _settingsButton.FlatAppearance.BorderSize = 1;
        _settingsButton.FlatAppearance.MouseOverBackColor = Theme.BrandDark;
        _settingsButton.Location = new Point(_headerPanel.Width - _settingsButton.Width - 24, 17);
        _headerPanel.Resize += (_, _) =>
            _settingsButton.Location = new Point(_headerPanel.Width - _settingsButton.Width - 24, 17);

        _headerPanel.Controls.Add(titleLabel);
        _headerPanel.Controls.Add(subtitleLabel);
        _headerPanel.Controls.Add(_settingsButton);
    }

    private void BuildSearchCard()
    {
        _searchCard = new Panel
        {
            Dock = DockStyle.Top,
            Height = 148,
            BackColor = Theme.Surface,
            Padding = new Padding(24, 16, 24, 16),
        };
        var bottomBorder = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Theme.Border };
        _searchCard.Controls.Add(bottomBorder);

        var fieldsRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 56,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoScroll = true,
        };

        _locationTextBox = new TextBox { Width = 260 };
        Theme.StyleTextBox(_locationTextBox);
        fieldsRow.Controls.Add(CreateField("Location", _locationTextBox, 260));

        var radiusPanel = new Panel { Width = 175, Height = 50 };
        var radiusLabel = new Label { Text = "Radius", Font = Theme.FontLabel, ForeColor = Theme.TextSecondary, AutoSize = true, Location = new Point(0, 0) };
        _radiusNumeric = new NumericUpDown { Minimum = 1, Maximum = 50, Value = 10, Width = 70, Location = new Point(0, 20), Font = Theme.FontBase };
        _unitCombo = new ComboBox { Width = 95, Location = new Point(78, 20) };
        Theme.StyleComboBox(_unitCombo);
        _unitCombo.Items.AddRange(new object[] { "Miles", "Kilometers" });
        _unitCombo.SelectedIndex = 0;
        radiusPanel.Controls.Add(radiusLabel);
        radiusPanel.Controls.Add(_radiusNumeric);
        radiusPanel.Controls.Add(_unitCombo);
        fieldsRow.Controls.Add(radiusPanel);

        _industryMultiSelect = new IndustryMultiSelectBox { Width = 220 };
        fieldsRow.Controls.Add(CreateField("Industry (select one or more)", _industryMultiSelect, 220));

        _customKeywordTextBox = new TextBox { Width = 220, Visible = false };
        Theme.StyleTextBox(_customKeywordTextBox);
        _customKeywordTextBox.PlaceholderText = "e.g. yoga studios";
        var customField = CreateField("Custom keyword", _customKeywordTextBox, 220);
        _customKeywordLabel = (Label)customField.Controls[0];
        customField.Visible = false;
        fieldsRow.Controls.Add(customField);

        _maxResultsCombo = new ComboBox { Width = 90 };
        Theme.StyleComboBox(_maxResultsCombo);
        _maxResultsCombo.Items.AddRange(new object[] { "20", "40", "60", "80", "100", "150", "200" });
        _maxResultsCombo.SelectedIndex = 0;
        fieldsRow.Controls.Add(CreateField("Max results", _maxResultsCombo, 90));

        _industryMultiSelect.SelectionChanged += (_, _) =>
        {
            customField.Visible = _industryMultiSelect.IsCustomChecked;
        };

        var actionsRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 40,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
        };

        _requireEmailCheckBox = new CheckBox
        {
            Text = "Only include businesses with an email address",
            AutoSize = true,
            Font = Theme.FontSmall,
            ForeColor = Theme.TextSecondary,
            Checked = true,
            Margin = new Padding(0, 12, 24, 0),
        };
        actionsRow.Controls.Add(_requireEmailCheckBox);

        _searchButton = new Button { Text = "Search", Width = 120, Margin = new Padding(0, 2, 8, 0) };
        Theme.StylePrimaryButton(_searchButton);
        actionsRow.Controls.Add(_searchButton);

        _cancelButton = new Button { Text = "Cancel", Width = 100, Margin = new Padding(0, 2, 0, 0), Enabled = false };
        Theme.StyleSecondaryButton(_cancelButton);
        actionsRow.Controls.Add(_cancelButton);

        _searchCard.Controls.Add(actionsRow);
        _searchCard.Controls.Add(fieldsRow);
    }

    private static Panel CreateField(string labelText, Control control, int width)
    {
        var panel = new Panel { Width = width, Height = 50, Margin = new Padding(0, 0, 20, 0) };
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

    private void BuildStatusBar()
    {
        _statusBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 30,
            BackColor = Theme.Background,
            Padding = new Padding(24, 4, 24, 4),
        };

        _statusLabel = new Label
        {
            Text = "Enter a location and industry, then click Search.",
            Font = Theme.FontSmall,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(24, 7),
        };

        _progressBar = new ProgressBar
        {
            Style = ProgressBarStyle.Marquee,
            MarqueeAnimationSpeed = 30,
            Width = 140,
            Height = 8,
            Visible = false,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        _progressBar.Location = new Point(_statusBar.Width - _progressBar.Width - 24, 10);
        _statusBar.Resize += (_, _) =>
            _progressBar.Location = new Point(_statusBar.Width - _progressBar.Width - 24, 10);

        _statusBar.Controls.Add(_statusLabel);
        _statusBar.Controls.Add(_progressBar);
    }

    private void BuildFooter()
    {
        _footerPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 56,
            BackColor = Theme.Surface,
            Padding = new Padding(24, 0, 24, 0),
        };
        var topBorder = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Theme.Border };
        _footerPanel.Controls.Add(topBorder);

        _resultCountLabel = new Label
        {
            Text = "No results yet",
            Font = Theme.FontBase,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(24, 18),
        };

        _exportButton = new Button
        {
            Text = "Export to Excel",
            Width = 160,
            Enabled = false,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        Theme.StylePrimaryButton(_exportButton);

        _saveToDbButton = new Button
        {
            Text = "Save to DB",
            Width = 140,
            Enabled = false,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        Theme.StyleSecondaryButton(_saveToDbButton);

        _sendProposalButton = new Button
        {
            Text = "Send Proposal",
            Width = 150,
            Enabled = false,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        Theme.StyleSecondaryButton(_sendProposalButton);

        void PositionFooterButtons()
        {
            _exportButton.Location = new Point(_footerPanel.Width - _exportButton.Width - 24, 11);
            _saveToDbButton.Location = new Point(_exportButton.Location.X - _saveToDbButton.Width - 12, 11);
            _sendProposalButton.Location = new Point(_saveToDbButton.Location.X - _sendProposalButton.Width - 12, 11);
        }

        PositionFooterButtons();
        _footerPanel.Resize += (_, _) => PositionFooterButtons();

        _footerPanel.Controls.Add(_resultCountLabel);
        _footerPanel.Controls.Add(_sendProposalButton);
        _footerPanel.Controls.Add(_saveToDbButton);
        _footerPanel.Controls.Add(_exportButton);
    }

    private void BuildResultsCard()
    {
        _resultsCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Background,
            Padding = new Padding(24, 16, 24, 16),
        };

        var selectionToolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 26,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
        };

        var selectAllLink = new LinkLabel
        {
            Text = "Select All",
            AutoSize = true,
            Font = Theme.FontSmall,
            LinkColor = Theme.Accent,
            Margin = new Padding(0, 4, 16, 0),
        };
        selectAllLink.LinkClicked += (_, _) => SetAllLeadsSelected(true);

        var clearSelectionLink = new LinkLabel
        {
            Text = "Clear Selection",
            AutoSize = true,
            Font = Theme.FontSmall,
            LinkColor = Theme.Accent,
            Margin = new Padding(0, 4, 0, 0),
        };
        clearSelectionLink.LinkClicked += (_, _) => SetAllLeadsSelected(false);

        selectionToolbar.Controls.Add(selectAllLink);
        selectionToolbar.Controls.Add(clearSelectionLink);

        _resultsGrid = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        Theme.StyleGrid(_resultsGrid);
        // The grid needs one editable column (the "Select" checkbox for proposal batches); a
        // grid-level ReadOnly=true overrides per-column settings, so it must come off here and
        // be re-applied to every other column individually once they're built.
        _resultsGrid.ReadOnly = false;
        BuildResultsGridColumns();

        _resultsCard.Controls.Add(_resultsGrid);
        _resultsCard.Controls.Add(selectionToolbar);
    }

    private void BuildResultsGridColumns()
    {
        _resultsGrid.Columns.Add(new DataGridViewCheckBoxColumn
        {
            Name = "Select",
            HeaderText = string.Empty,
            DataPropertyName = nameof(Lead.IsSelected),
            FillWeight = 36,
            Resizable = DataGridViewTriState.False,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        });
        _resultsGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Name",
            HeaderText = "Business Name",
            DataPropertyName = nameof(Lead.Name),
            FillWeight = 160,
        });
        _resultsGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Category",
            HeaderText = "Category",
            DataPropertyName = nameof(Lead.Category),
            FillWeight = 110,
        });
        _resultsGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Address",
            HeaderText = "Address",
            DataPropertyName = nameof(Lead.Address),
            FillWeight = 220,
        });
        _resultsGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Phone",
            HeaderText = "Phone",
            DataPropertyName = nameof(Lead.Phone),
            FillWeight = 110,
        });
        _resultsGrid.Columns.Add(new DataGridViewLinkColumn
        {
            Name = "Website",
            HeaderText = "Website",
            DataPropertyName = nameof(Lead.Website),
            FillWeight = 150,
            TrackVisitedState = false,
            LinkColor = Theme.Accent,
            LinkBehavior = LinkBehavior.HoverUnderline,
        });
        _resultsGrid.Columns.Add(new DataGridViewLinkColumn
        {
            Name = "Email",
            HeaderText = "Email",
            DataPropertyName = nameof(Lead.Email),
            FillWeight = 150,
            TrackVisitedState = false,
            LinkColor = Theme.Accent,
            LinkBehavior = LinkBehavior.HoverUnderline,
        });
        _resultsGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Rating",
            HeaderText = "Rating",
            DataPropertyName = nameof(Lead.Rating),
            FillWeight = 70,
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter, Format = "0.0" },
        });
        _resultsGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Reviews",
            HeaderText = "Reviews",
            DataPropertyName = nameof(Lead.ReviewCount),
            FillWeight = 75,
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter },
        });
        _resultsGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Status",
            HeaderText = "Status",
            DataPropertyName = nameof(Lead.BusinessStatus),
            FillWeight = 95,
        });

        // Only the "Select" checkbox column should actually be editable — everything else stays
        // display-only, same as before the grid-level ReadOnly had to come off.
        foreach (DataGridViewColumn column in _resultsGrid.Columns)
        {
            if (column.Name != "Select")
            {
                column.ReadOnly = true;
            }
        }
    }
}
