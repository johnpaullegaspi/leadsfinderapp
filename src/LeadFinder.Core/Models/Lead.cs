namespace LeadFinder.Core.Models;

/// <summary>
/// A single business record discovered by a search.
/// </summary>
public sealed class Lead
{
    public string PlaceId { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string Address { get; init; } = string.Empty;
    public string Phone { get; init; } = string.Empty;
    public string Website { get; init; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public double? Rating { get; init; }
    public int? ReviewCount { get; init; }
    public string BusinessStatus { get; init; } = string.Empty;

    /// <summary>UI-only: whether this row's checkbox is checked in the results grid, to pick
    /// which leads a "Send Proposal" batch should cover. Never persisted.</summary>
    public bool IsSelected { get; set; }
}
