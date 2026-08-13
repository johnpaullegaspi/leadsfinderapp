namespace LeadFinder.Core.Models;

public enum DistanceUnit
{
    Miles,
    Kilometers,
}

/// <summary>
/// Parameters for a single lead search.
/// </summary>
public sealed class SearchCriteria
{
    public required string Location { get; init; }
    public required double Radius { get; init; }
    public required DistanceUnit Unit { get; init; }

    /// <summary>
    /// One search query per selected industry (plus the custom keyword, if provided). Each is
    /// run as its own Places Text Search query and the results are merged and de-duplicated.
    /// </summary>
    public required IReadOnlyList<string> Keywords { get; init; }

    public int MaxResults { get; init; } = 20;

    /// <summary>
    /// When true (the default), businesses with no discoverable email address are looked up
    /// but then dropped from the results — email discovery still runs either way, since a
    /// business's email is still useful information even when it isn't required.
    /// </summary>
    public bool RequireEmail { get; init; } = true;

    public double RadiusInMeters => Unit == DistanceUnit.Miles ? Radius * 1609.344 : Radius * 1000.0;

    /// <summary>Human-readable summary of the search keywords, e.g. for the Excel export subtitle.</summary>
    public string KeywordsSummary => string.Join(", ", Keywords);
}
