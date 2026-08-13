using LeadFinder.Core.Models;

namespace LeadFinder.Core.Services;

/// <summary>
/// Searches for businesses near a point using a text query.
/// </summary>
public interface IPlacesService
{
    Task<List<Lead>> SearchAsync(
        string keyword,
        GeoPoint center,
        double radiusMeters,
        int maxResults,
        string apiKey,
        IProgress<string>? progress,
        CancellationToken cancellationToken);

    /// <summary>
    /// Runs one search per keyword (e.g. one per selected industry) and merges the results,
    /// de-duplicating by Google Place ID, up to a combined <paramref name="maxResults"/> total.
    /// </summary>
    Task<List<Lead>> SearchMultipleAsync(
        IReadOnlyList<string> keywords,
        GeoPoint center,
        double radiusMeters,
        int maxResults,
        string apiKey,
        IProgress<string>? progress,
        CancellationToken cancellationToken);
}
