using LeadFinder.Core.Models;

namespace LeadFinder.Core.Services;

/// <summary>
/// Best-effort discovery of a public contact email address from a business's website.
/// </summary>
public interface IEmailDiscoveryService
{
    /// <summary>
    /// Attempts to fill in the <see cref="Lead.Email"/> field for every lead that has a website,
    /// running requests with limited concurrency. Failures are swallowed per-lead; a lead simply
    /// keeps an empty email if none could be found.
    /// </summary>
    Task DiscoverEmailsAsync(IReadOnlyList<Lead> leads, IProgress<string>? progress, CancellationToken cancellationToken);
}
