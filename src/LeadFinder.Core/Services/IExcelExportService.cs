using LeadFinder.Core.Models;

namespace LeadFinder.Core.Services;

/// <summary>
/// Exports search results to a formatted .xlsx workbook.
/// </summary>
public interface IExcelExportService
{
    Task ExportAsync(IReadOnlyList<Lead> leads, SearchCriteria criteria, string filePath, CancellationToken cancellationToken);
}
