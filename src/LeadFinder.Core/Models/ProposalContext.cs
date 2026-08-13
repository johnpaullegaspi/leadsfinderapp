namespace LeadFinder.Core.Models;

/// <summary>
/// Everything the cold-outreach email writer needs to personalize one business's email.
/// Fields Lead Finder cannot know for certain — a named contact person, a business
/// description, a Facebook page — are left blank when not supplied. The prompt is
/// instructed to use only the information given and never invent or display a missing
/// field, so leaving these blank is intentional rather than a fallback.
/// </summary>
public sealed class ProposalContext
{
    public required string BusinessName { get; init; }
    public string ContactName { get; init; } = string.Empty;
    public required string BusinessCategory { get; init; }
    public string BusinessDescription { get; init; } = string.Empty;
    public string Location { get; init; } = string.Empty;
    public string WebsiteUrl { get; init; } = string.Empty;
    public string FacebookUrl { get; init; } = string.Empty;
    public string AdditionalNotes { get; init; } = string.Empty;

    /// <summary>
    /// Builds a proposal context from a search result. Only the fields Lead Finder can
    /// actually determine from a Places search (name, category, address, website) are
    /// filled in; everything else (a named contact, a description, a Facebook page)
    /// isn't currently captured by a search and is left blank for the writer to omit,
    /// plus whatever the user typed into the optional "Additional notes" batch field.
    /// </summary>
    public static ProposalContext FromLead(Lead lead, ProposalBatchOptions options)
    {
        return new ProposalContext
        {
            BusinessName = lead.Name,
            BusinessCategory = lead.Category,
            Location = lead.Address,
            WebsiteUrl = lead.Website,
            AdditionalNotes = options.AdditionalNotes,
        };
    }
}
