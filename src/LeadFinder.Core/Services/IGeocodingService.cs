namespace LeadFinder.Core.Services;

public readonly record struct GeoPoint(double Latitude, double Longitude);

/// <summary>
/// Resolves a free-text address or city into geographic coordinates.
/// </summary>
public interface IGeocodingService
{
    Task<GeoPoint> GeocodeAsync(string address, string apiKey, CancellationToken cancellationToken);
}
