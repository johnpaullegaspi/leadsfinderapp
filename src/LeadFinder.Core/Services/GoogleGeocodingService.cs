using System.Net.Http.Json;
using System.Text.Json.Serialization;
using LeadFinder.Core.Exceptions;

namespace LeadFinder.Core.Services;

/// <summary>
/// Resolves addresses to coordinates using the Google Geocoding API.
/// </summary>
public sealed class GoogleGeocodingService : IGeocodingService
{
    private const string Endpoint = "https://maps.googleapis.com/maps/api/geocode/json";

    private readonly HttpClient _httpClient;

    public GoogleGeocodingService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<GeoPoint> GeocodeAsync(string address, string apiKey, CancellationToken cancellationToken)
    {
        var url = $"{Endpoint}?address={Uri.EscapeDataString(address)}&key={Uri.EscapeDataString(apiKey)}";

        GeocodeResponse? response;
        try
        {
            response = await _httpClient.GetFromJsonAsync<GeocodeResponse>(url, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new LeadFinderException("Could not reach Google's geocoding service. Check your internet connection.", ex);
        }

        if (response is null)
        {
            throw new LeadFinderException("Google's geocoding service returned an empty response.");
        }

        switch (response.Status)
        {
            case "OK":
                break;
            case "ZERO_RESULTS":
                throw new LeadFinderException($"Could not find a location matching \"{address}\". Try a more specific city or address.");
            case "REQUEST_DENIED":
                throw new LeadFinderException("Google rejected the request. Verify your API key is valid and the Geocoding API is enabled for it.");
            case "OVER_QUERY_LIMIT":
                throw new LeadFinderException("Google's query limit was reached for this API key.");
            default:
                throw new LeadFinderException($"Geocoding failed: {response.Status}");
        }

        var result = response.Results?.FirstOrDefault();
        if (result is null)
        {
            throw new LeadFinderException($"Could not find a location matching \"{address}\".");
        }

        return new GeoPoint(result.Geometry.Location.Lat, result.Geometry.Location.Lng);
    }

    private sealed class GeocodeResponse
    {
        [JsonPropertyName("results")]
        public List<GeocodeResult>? Results { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;
    }

    private sealed class GeocodeResult
    {
        [JsonPropertyName("geometry")]
        public GeocodeGeometry Geometry { get; set; } = new();
    }

    private sealed class GeocodeGeometry
    {
        [JsonPropertyName("location")]
        public GeocodeLocation Location { get; set; } = new();
    }

    private sealed class GeocodeLocation
    {
        [JsonPropertyName("lat")]
        public double Lat { get; set; }

        [JsonPropertyName("lng")]
        public double Lng { get; set; }
    }
}
