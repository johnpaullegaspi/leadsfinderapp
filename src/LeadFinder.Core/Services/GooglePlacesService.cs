using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using LeadFinder.Core.Exceptions;
using LeadFinder.Core.Models;

namespace LeadFinder.Core.Services;

/// <summary>
/// Searches for businesses using the Places API (New) Text Search endpoint, constrained to a
/// bounding rectangle approximating the caller's radius so results are kept close to the
/// requested area rather than merely biased toward it. A rectangle is used (rather than a
/// circle) because Text Search's <c>locationRestriction</c> field only supports rectangles —
/// circles are only valid inside <c>locationBias</c>, which is a soft bias, not a hard
/// restriction, so it wouldn't actually keep results within the requested radius.
/// </summary>
public sealed class GooglePlacesService : IPlacesService
{
    private const string SearchUrl = "https://places.googleapis.com/v1/places:searchText";

    private const string FieldMask =
        "places.id,places.displayName,places.formattedAddress,places.nationalPhoneNumber," +
        "places.internationalPhoneNumber,places.websiteUri,places.rating,places.userRatingCount," +
        "places.businessStatus,places.primaryTypeDisplayName,nextPageToken";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;

    public GooglePlacesService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<Lead>> SearchAsync(
        string keyword,
        GeoPoint center,
        double radiusMeters,
        int maxResults,
        string apiKey,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        var leads = new List<Lead>();
        string? pageToken = null;
        var pageNumber = 1;

        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            progress?.Report(pageNumber == 1 ? "Searching for businesses..." : $"Fetching more results (page {pageNumber})...");

            var pageSize = Math.Clamp(maxResults - leads.Count, 1, 20);
            var response = await SearchPageAsync(keyword, center, radiusMeters, pageSize, pageToken, apiKey, cancellationToken);

            if (response.Places is not null)
            {
                leads.AddRange(response.Places.Select(MapToLead));
            }

            pageToken = response.NextPageToken;
            pageNumber++;

            if (!string.IsNullOrEmpty(pageToken) && leads.Count < maxResults)
            {
                // A freshly issued page token needs a moment before Google will honor it.
                await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
            }
        }
        while (!string.IsNullOrEmpty(pageToken) && leads.Count < maxResults);

        return leads;
    }

    public async Task<List<Lead>> SearchMultipleAsync(
        IReadOnlyList<string> keywords,
        GeoPoint center,
        double radiusMeters,
        int maxResults,
        string apiKey,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        var merged = new Dictionary<string, Lead>(StringComparer.OrdinalIgnoreCase);

        foreach (var keyword in keywords)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var remaining = maxResults - merged.Count;
            if (remaining <= 0)
            {
                break;
            }

            // Prefix progress messages with the keyword so multi-industry searches read clearly
            // ("restaurants: Searching for businesses..." rather than just "Searching...").
            var keywordProgress = new Progress<string>(message => progress?.Report($"{keyword}: {message}"));

            var results = await SearchAsync(keyword, center, radiusMeters, remaining, apiKey, keywordProgress, cancellationToken);
            foreach (var lead in results)
            {
                var key = !string.IsNullOrEmpty(lead.PlaceId) ? lead.PlaceId : $"{lead.Name}|{lead.Address}";
                merged.TryAdd(key, lead);
            }
        }

        return merged.Values.Take(maxResults).ToList();
    }

    private async Task<SearchTextResponse> SearchPageAsync(
        string keyword,
        GeoPoint center,
        double radiusMeters,
        int pageSize,
        string? pageToken,
        string apiKey,
        CancellationToken cancellationToken)
    {
        // Google requires every paged request to resend the same search parameters as the
        // initial request (maxResultCount/pageSize is the one documented exception) — so
        // locationRestriction must be included identically here even on page 2+, not omitted.
        var requestBody = new SearchTextRequest
        {
            TextQuery = keyword,
            MaxResultCount = pageSize,
            PageToken = pageToken,
            LocationRestriction = new LocationRestriction
            {
                Rectangle = BuildBoundingRectangle(center, Math.Clamp(radiusMeters, 1, 50_000)),
            },
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, SearchUrl)
        {
            Content = JsonContent.Create(requestBody, options: JsonOptions),
        };
        request.Headers.Add("X-Goog-Api-Key", apiKey);
        request.Headers.Add("X-Goog-FieldMask", FieldMask);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        HttpResponseMessage httpResponse;
        try
        {
            httpResponse = await _httpClient.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new LeadFinderException("Could not reach Google Places. Check your internet connection.", ex);
        }

        var body = await httpResponse.Content.ReadAsStringAsync(cancellationToken);

        if (!httpResponse.IsSuccessStatusCode)
        {
            throw new LeadFinderException(BuildErrorMessage(httpResponse.StatusCode, body));
        }

        try
        {
            return JsonSerializer.Deserialize<SearchTextResponse>(body, JsonOptions) ?? new SearchTextResponse();
        }
        catch (JsonException ex)
        {
            throw new LeadFinderException("Google returned an unexpected response format.", ex);
        }
    }

    private static string BuildErrorMessage(System.Net.HttpStatusCode statusCode, string body)
    {
        string? apiMessage = null;
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error", out var errorElement) &&
                errorElement.TryGetProperty("message", out var messageElement))
            {
                apiMessage = messageElement.GetString();
            }
        }
        catch (JsonException)
        {
            // fall through to a generic message below
        }

        return statusCode switch
        {
            System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden =>
                "Google rejected the request. Verify your API key is valid and that the \"Places API (New)\" is enabled and billing is active on your Google Cloud project.",
            System.Net.HttpStatusCode.TooManyRequests =>
                "Google's request quota was reached for this API key. Try again later.",
            _ => apiMessage is null
                ? $"Places search failed ({(int)statusCode} {statusCode})."
                : $"Places search failed: {apiMessage}",
        };
    }

    private static Lead MapToLead(PlaceResult place)
    {
        var phone = string.IsNullOrEmpty(place.NationalPhoneNumber)
            ? place.InternationalPhoneNumber
            : place.NationalPhoneNumber;

        return new Lead
        {
            PlaceId = place.Id ?? string.Empty,
            Name = place.DisplayName?.Text ?? string.Empty,
            Category = place.PrimaryTypeDisplayName?.Text ?? string.Empty,
            Address = place.FormattedAddress ?? string.Empty,
            Phone = phone ?? string.Empty,
            Website = place.WebsiteUri ?? string.Empty,
            Rating = place.Rating,
            ReviewCount = place.UserRatingCount,
            BusinessStatus = FormatStatus(place.BusinessStatus),
        };
    }

    private static string FormatStatus(string? status) => status switch
    {
        "OPERATIONAL" => "Open",
        "CLOSED_TEMPORARILY" => "Temporarily Closed",
        "CLOSED_PERMANENTLY" => "Permanently Closed",
        _ => string.Empty,
    };

    /// <summary>
    /// Approximates a circular search radius as an axis-aligned bounding rectangle (the only
    /// shape Text Search's <c>locationRestriction</c> accepts). The rectangle's corners fall
    /// slightly outside the true circle, so a handful of results a bit past the requested
    /// radius may appear — an acceptable trade-off for a hard "stay near here" boundary.
    /// </summary>
    private static Rectangle BuildBoundingRectangle(GeoPoint center, double radiusMeters)
    {
        const double MetersPerDegreeLatitude = 111_320.0;

        var latDelta = radiusMeters / MetersPerDegreeLatitude;
        var cosLatitude = Math.Cos(center.Latitude * Math.PI / 180.0);
        var lngDelta = radiusMeters / (MetersPerDegreeLatitude * Math.Max(Math.Abs(cosLatitude), 0.01));

        return new Rectangle
        {
            Low = new LatLng { Latitude = center.Latitude - latDelta, Longitude = center.Longitude - lngDelta },
            High = new LatLng { Latitude = center.Latitude + latDelta, Longitude = center.Longitude + lngDelta },
        };
    }

    private sealed class SearchTextRequest
    {
        [JsonPropertyName("textQuery")]
        public string TextQuery { get; set; } = string.Empty;

        [JsonPropertyName("maxResultCount")]
        public int MaxResultCount { get; set; }

        [JsonPropertyName("locationRestriction")]
        public LocationRestriction? LocationRestriction { get; set; }

        [JsonPropertyName("pageToken")]
        public string? PageToken { get; set; }
    }

    private sealed class LocationRestriction
    {
        [JsonPropertyName("rectangle")]
        public Rectangle Rectangle { get; set; } = new();
    }

    private sealed class Rectangle
    {
        [JsonPropertyName("low")]
        public LatLng Low { get; set; } = new();

        [JsonPropertyName("high")]
        public LatLng High { get; set; } = new();
    }

    private sealed class LatLng
    {
        [JsonPropertyName("latitude")]
        public double Latitude { get; set; }

        [JsonPropertyName("longitude")]
        public double Longitude { get; set; }
    }

    private sealed class SearchTextResponse
    {
        [JsonPropertyName("places")]
        public List<PlaceResult>? Places { get; set; }

        [JsonPropertyName("nextPageToken")]
        public string? NextPageToken { get; set; }
    }

    private sealed class PlaceResult
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("displayName")]
        public LocalizedText? DisplayName { get; set; }

        [JsonPropertyName("formattedAddress")]
        public string? FormattedAddress { get; set; }

        [JsonPropertyName("nationalPhoneNumber")]
        public string? NationalPhoneNumber { get; set; }

        [JsonPropertyName("internationalPhoneNumber")]
        public string? InternationalPhoneNumber { get; set; }

        [JsonPropertyName("websiteUri")]
        public string? WebsiteUri { get; set; }

        [JsonPropertyName("rating")]
        public double? Rating { get; set; }

        [JsonPropertyName("userRatingCount")]
        public int? UserRatingCount { get; set; }

        [JsonPropertyName("businessStatus")]
        public string? BusinessStatus { get; set; }

        [JsonPropertyName("primaryTypeDisplayName")]
        public LocalizedText? PrimaryTypeDisplayName { get; set; }
    }

    private sealed class LocalizedText
    {
        [JsonPropertyName("text")]
        public string? Text { get; set; }
    }
}
