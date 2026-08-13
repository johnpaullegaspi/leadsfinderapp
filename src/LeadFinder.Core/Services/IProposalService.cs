using LeadFinder.Core.Models;

namespace LeadFinder.Core.Services;

/// <summary>
/// Writes a personalized business proposal (in Markdown) for one lead, tailored to its
/// business category.
/// </summary>
public interface IProposalService
{
    /// <summary>
    /// Generates the full proposal document for <paramref name="context"/>. The returned text
    /// is the complete Markdown proposal — no additional commentary — ready to be converted to
    /// an HTML email body.
    /// </summary>
    Task<string> GenerateProposalAsync(ProposalContext context, string apiKey, string model, CancellationToken cancellationToken);
}
