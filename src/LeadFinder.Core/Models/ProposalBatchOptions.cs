namespace LeadFinder.Core.Models;

/// <summary>
/// Optional details entered once in the Send Proposals dialog and applied to every
/// selected lead in the batch. Left blank, the cold-outreach writer simply won't
/// mention anything extra — see <see cref="ProposalContext"/>.
/// </summary>
public sealed class ProposalBatchOptions
{
    public string AdditionalNotes { get; init; } = string.Empty;

    public static readonly ProposalBatchOptions Empty = new();
}
