using ClosedXML.Excel;
using LeadFinder.Core.Models;

namespace LeadFinder.Core.Services;

/// <summary>
/// Builds a polished, ready-to-share workbook: a title banner with the search summary,
/// a styled header row, banded rows, live hyperlinks, and a frozen header for scrolling.
/// </summary>
public sealed class ExcelExportService : IExcelExportService
{
    private static readonly XLColor BrandColor = XLColor.FromHtml("#1E3A5F");
    private static readonly XLColor BandColor = XLColor.FromHtml("#F2F5F9");
    private static readonly XLColor BorderColor = XLColor.FromHtml("#D9DFE7");
    private static readonly XLColor LinkColor = XLColor.FromHtml("#1D6FB8");

    private static readonly (string Header, double Width)[] Columns =
    {
        ("Business Name", 30),
        ("Category", 20),
        ("Address", 42),
        ("Phone", 17),
        ("Website", 32),
        ("Email", 28),
        ("Rating", 9),
        ("Reviews", 10),
        ("Status", 16),
    };

    public Task ExportAsync(IReadOnlyList<Lead> leads, SearchCriteria criteria, string filePath, CancellationToken cancellationToken)
    {
        return Task.Run(() => Build(leads, criteria, filePath, cancellationToken), cancellationToken);
    }

    private static void Build(IReadOnlyList<Lead> leads, SearchCriteria criteria, string filePath, CancellationToken cancellationToken)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Leads");

        var columnCount = Columns.Length;
        const int titleRow = 1;
        const int subtitleRow = 2;
        const int headerRow = 4;
        var firstDataRow = headerRow + 1;

        // Title banner
        var titleRange = ws.Range(titleRow, 1, titleRow, columnCount);
        titleRange.Merge();
        ws.Cell(titleRow, 1).Value = "Lead Finder — Search Results";
        titleRange.Style.Font.Bold = true;
        titleRange.Style.Font.FontSize = 16;
        titleRange.Style.Font.FontColor = XLColor.White;
        titleRange.Style.Fill.BackgroundColor = BrandColor;
        titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        titleRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        ws.Row(titleRow).Height = 30;

        // Subtitle: search summary + generated timestamp
        var unit = criteria.Unit == DistanceUnit.Miles ? "mi" : "km";
        var summary = $"\"{criteria.KeywordsSummary}\" near {criteria.Location} · {criteria.Radius:0.#} {unit} radius " +
                      $"· {leads.Count} result{(leads.Count == 1 ? "" : "s")} · Generated {DateTime.Now:MMM d, yyyy h:mm tt}";
        var subtitleRange = ws.Range(subtitleRow, 1, subtitleRow, columnCount);
        subtitleRange.Merge();
        ws.Cell(subtitleRow, 1).Value = summary;
        subtitleRange.Style.Font.FontSize = 10;
        subtitleRange.Style.Font.FontColor = XLColor.FromHtml("#5B6472");
        subtitleRange.Style.Font.Italic = true;
        subtitleRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        ws.Row(subtitleRow).Height = 20;

        // Header row
        for (var c = 0; c < columnCount; c++)
        {
            var cell = ws.Cell(headerRow, c + 1);
            cell.Value = Columns[c].Header;
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = BrandColor;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Border.BottomBorder = XLBorderStyleValues.Medium;
            cell.Style.Border.BottomBorderColor = XLColor.White;
        }
        ws.Row(headerRow).Height = 22;

        // Data rows
        var row = firstDataRow;
        foreach (var lead in leads)
        {
            cancellationToken.ThrowIfCancellationRequested();

            ws.Cell(row, 1).Value = lead.Name;
            ws.Cell(row, 2).Value = lead.Category;
            ws.Cell(row, 3).Value = lead.Address;
            ws.Cell(row, 4).Value = lead.Phone;
            SetLinkCell(ws.Cell(row, 5), lead.Website);
            SetLinkCell(ws.Cell(row, 6), lead.Email, isEmail: true);
            if (lead.Rating.HasValue) ws.Cell(row, 7).Value = lead.Rating.Value; else ws.Cell(row, 7).Value = string.Empty;
            if (lead.ReviewCount.HasValue) ws.Cell(row, 8).Value = lead.ReviewCount.Value; else ws.Cell(row, 8).Value = string.Empty;
            ws.Cell(row, 9).Value = lead.BusinessStatus;

            var dataRange = ws.Range(row, 1, row, columnCount);
            dataRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            dataRange.Style.Border.OutsideBorderColor = BorderColor;
            if ((row - firstDataRow) % 2 == 1)
            {
                dataRange.Style.Fill.BackgroundColor = BandColor;
            }

            ws.Cell(row, 7).Style.NumberFormat.Format = "0.0";
            ws.Cell(row, 7).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            ws.Cell(row, 8).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            row++;
        }

        var lastRow = Math.Max(row - 1, headerRow);

        for (var c = 0; c < columnCount; c++)
        {
            ws.Column(c + 1).Width = Columns[c].Width;
        }

        if (leads.Count > 0)
        {
            ws.Range(headerRow, 1, lastRow, columnCount).SetAutoFilter();
        }

        ws.SheetView.FreezeRows(headerRow);
        ws.SheetView.FreezeColumns(0);

        workbook.SaveAs(filePath);
    }

    private static void SetLinkCell(IXLCell cell, string value, bool isEmail = false)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            cell.Value = string.Empty;
            return;
        }

        cell.Value = value;
        cell.SetHyperlink(new XLHyperlink(isEmail ? $"mailto:{value}" : value));
        cell.Style.Font.FontColor = LinkColor;
        cell.Style.Font.Underline = XLFontUnderlineValues.Single;
    }
}
