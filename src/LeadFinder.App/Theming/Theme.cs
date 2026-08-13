namespace LeadFinder.App.Theming;

/// <summary>
/// Central palette and typography for the app. Keeping every color/font in one place
/// is what makes the flat, minimalist look consistent across forms.
/// </summary>
internal static class Theme
{
    public static readonly Color Background = ColorTranslator.FromHtml("#F5F7FA");
    public static readonly Color Surface = Color.White;
    public static readonly Color Border = ColorTranslator.FromHtml("#E1E5EA");

    public static readonly Color Brand = ColorTranslator.FromHtml("#1E3A5F");
    public static readonly Color BrandDark = ColorTranslator.FromHtml("#16293F");
    public static readonly Color Accent = ColorTranslator.FromHtml("#1D6FB8");
    public static readonly Color AccentHover = ColorTranslator.FromHtml("#155A96");

    public static readonly Color TextPrimary = ColorTranslator.FromHtml("#1F2937");
    public static readonly Color TextSecondary = ColorTranslator.FromHtml("#5B6472");
    public static readonly Color TextOnBrand = Color.White;

    public static readonly Color RowBand = ColorTranslator.FromHtml("#F2F5F9");
    public static readonly Color Success = ColorTranslator.FromHtml("#2E7D5B");
    public static readonly Color Danger = ColorTranslator.FromHtml("#C0392B");

    public static readonly Font FontBase = new("Segoe UI", 9.5f, FontStyle.Regular);
    public static readonly Font FontSmall = new("Segoe UI", 8.5f, FontStyle.Regular);
    public static readonly Font FontLabel = new("Segoe UI Semibold", 9f, FontStyle.Regular);
    public static readonly Font FontHeading = new("Segoe UI Semibold", 15f, FontStyle.Regular);
    public static readonly Font FontSubheading = new("Segoe UI", 9.5f, FontStyle.Regular);
    public static readonly Font FontButton = new("Segoe UI Semibold", 9.5f, FontStyle.Regular);

    /// <summary>Applies the standard flat, borderless look to a primary/accent button.</summary>
    public static void StylePrimaryButton(Button button)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = AccentHover;
        button.FlatAppearance.MouseDownBackColor = BrandDark;
        button.BackColor = Accent;
        button.ForeColor = TextOnBrand;
        button.Font = FontButton;
        button.Cursor = Cursors.Hand;
        button.Height = 34;
        button.TextAlign = ContentAlignment.MiddleCenter;
        button.UseVisualStyleBackColor = false;
    }

    /// <summary>Applies the standard flat, outlined look to a secondary button.</summary>
    public static void StyleSecondaryButton(Button button)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.BorderColor = Border;
        button.FlatAppearance.MouseOverBackColor = Background;
        button.BackColor = Surface;
        button.ForeColor = TextPrimary;
        button.Font = FontButton;
        button.Cursor = Cursors.Hand;
        button.Height = 34;
        button.TextAlign = ContentAlignment.MiddleCenter;
        button.UseVisualStyleBackColor = false;
    }

    public static void StyleTextBox(TextBox textBox)
    {
        textBox.Font = FontBase;
        textBox.BorderStyle = BorderStyle.FixedSingle;
    }

    public static void StyleComboBox(ComboBox comboBox)
    {
        comboBox.Font = FontBase;
        comboBox.FlatStyle = FlatStyle.Flat;
        comboBox.DropDownStyle = ComboBoxStyle.DropDownList;
    }

    /// <summary>Applies the flat, banded, borderless grid look used for search results.</summary>
    public static void StyleGrid(DataGridView grid)
    {
        grid.BackgroundColor = Surface;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = Border;
        grid.RowHeadersVisible = false;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.ReadOnly = true;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.RowTemplate.Height = 30;
        grid.EnableHeadersVisualStyles = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.ColumnHeadersHeight = 38;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Brand;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = TextOnBrand;
        grid.ColumnHeadersDefaultCellStyle.Font = FontLabel;
        grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 0, 0);
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;

        grid.DefaultCellStyle.Font = FontBase;
        grid.DefaultCellStyle.ForeColor = TextPrimary;
        grid.DefaultCellStyle.SelectionBackColor = ColorTranslator.FromHtml("#DCE9F7");
        grid.DefaultCellStyle.SelectionForeColor = TextPrimary;
        grid.DefaultCellStyle.Padding = new Padding(8, 0, 4, 0);
        grid.AlternatingRowsDefaultCellStyle.BackColor = RowBand;
    }
}
