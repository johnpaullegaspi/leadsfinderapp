using LeadFinder.App.Theming;
using LeadFinder.Core.Models;

namespace LeadFinder.App.Controls;

/// <summary>
/// A compact, ComboBox-styled control that opens a checklist popup so the user can select
/// multiple industries at once (plus an optional custom keyword). Shows a live "N selected"
/// summary in the closed state, matching the look of the app's other dropdowns.
/// </summary>
public sealed class IndustryMultiSelectBox : Panel
{
    public event EventHandler? SelectionChanged;

    private readonly Label _summaryLabel;
    private readonly CheckedListBox _checkedListBox;
    private readonly ToolStripDropDown _dropDown;

    public IndustryMultiSelectBox()
    {
        Height = 28;
        BorderStyle = BorderStyle.FixedSingle;
        BackColor = Theme.Surface;
        Cursor = Cursors.Hand;

        _summaryLabel = new Label
        {
            Text = "Select industries...",
            Font = Theme.FontBase,
            ForeColor = Theme.TextSecondary,
            AutoEllipsis = true,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(6, 0, 2, 0),
            BackColor = Theme.Surface,
            Cursor = Cursors.Hand,
        };

        var arrowLabel = new Label
        {
            Text = "▾",
            Dock = DockStyle.Right,
            Width = 20,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Theme.TextSecondary,
            BackColor = Theme.Surface,
            Cursor = Cursors.Hand,
        };

        Controls.Add(_summaryLabel);
        Controls.Add(arrowLabel);

        _checkedListBox = new CheckedListBox
        {
            Dock = DockStyle.Fill,
            CheckOnClick = true,
            BorderStyle = BorderStyle.None,
            Font = Theme.FontBase,
            IntegralHeight = false,
        };
        foreach (var industry in Industry.Presets)
        {
            _checkedListBox.Items.Add(industry);
        }
        _checkedListBox.ItemCheck += OnItemCheck;

        var selectAllLink = new LinkLabel
        {
            Text = "Select All",
            AutoSize = true,
            Font = Theme.FontSmall,
            LinkColor = Theme.Accent,
            Margin = new Padding(6, 5, 0, 4),
        };
        selectAllLink.LinkClicked += (_, _) => SetAllChecked(true);

        var clearAllLink = new LinkLabel
        {
            Text = "Clear All",
            AutoSize = true,
            Font = Theme.FontSmall,
            LinkColor = Theme.Accent,
            Margin = new Padding(14, 5, 0, 4),
        };
        clearAllLink.LinkClicked += (_, _) => SetAllChecked(false);

        var linkRow = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = false,
            Height = 26,
            Dock = DockStyle.Top,
        };
        linkRow.Controls.Add(selectAllLink);
        linkRow.Controls.Add(clearAllLink);

        var popupHost = new Panel
        {
            Width = 260,
            Height = 300,
            BackColor = Theme.Surface,
            Padding = new Padding(1),
        };
        popupHost.Controls.Add(_checkedListBox);
        popupHost.Controls.Add(linkRow);

        var hostItem = new ToolStripControlHost(popupHost)
        {
            Padding = Padding.Empty,
            Margin = Padding.Empty,
            AutoSize = false,
            Size = popupHost.Size,
        };

        _dropDown = new ToolStripDropDown { Padding = Padding.Empty };
        _dropDown.Items.Add(hostItem);

        Click += (_, _) => ToggleDropDown();
        _summaryLabel.Click += (_, _) => ToggleDropDown();
        arrowLabel.Click += (_, _) => ToggleDropDown();
    }

    /// <summary>Every checked industry, excluding the "Custom keyword..." sentinel.</summary>
    public IReadOnlyList<Industry> SelectedIndustries =>
        _checkedListBox.CheckedItems.Cast<Industry>().Where(i => i != Industry.Custom).ToList();

    public bool IsCustomChecked =>
        _checkedListBox.CheckedItems.Cast<Industry>().Any(i => i == Industry.Custom);

    public void ClearSelection() => SetAllChecked(false);

    private void ToggleDropDown()
    {
        if (_dropDown.Visible)
        {
            _dropDown.Close();
        }
        else
        {
            _dropDown.Show(this, new Point(0, Height));
        }
    }

    private void SetAllChecked(bool isChecked)
    {
        for (var i = 0; i < _checkedListBox.Items.Count; i++)
        {
            _checkedListBox.SetItemChecked(i, isChecked);
        }
        UpdateSummary();
    }

    private void OnItemCheck(object? sender, ItemCheckEventArgs e)
    {
        // ItemCheck fires *before* CheckedItems reflects the pending change, so build the
        // post-change list of checked industries ourselves rather than reading CheckedItems.
        var willBeChecked = new List<Industry>();
        for (var i = 0; i < _checkedListBox.Items.Count; i++)
        {
            var isChecked = i == e.Index ? e.NewValue == CheckState.Checked : _checkedListBox.GetItemChecked(i);
            if (isChecked)
            {
                willBeChecked.Add((Industry)_checkedListBox.Items[i]!);
            }
        }
        ApplySummary(willBeChecked);
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateSummary()
    {
        ApplySummary(_checkedListBox.CheckedItems.Cast<Industry>().ToList());
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ApplySummary(IReadOnlyList<Industry> checkedIndustries)
    {
        _summaryLabel.Text = checkedIndustries.Count switch
        {
            0 => "Select industries...",
            1 => checkedIndustries[0].DisplayName,
            _ => $"{checkedIndustries.Count} industries selected",
        };
        _summaryLabel.ForeColor = checkedIndustries.Count == 0 ? Theme.TextSecondary : Theme.TextPrimary;
    }
}
