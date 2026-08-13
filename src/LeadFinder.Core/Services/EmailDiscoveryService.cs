using System.Text.RegularExpressions;
using LeadFinder.Core.Models;

namespace LeadFinder.Core.Services;

/// <summary>
/// Scrapes a business's public website for a contact email address. This is inherently
/// best-effort: many sites hide their email behind a contact form, and this service does
/// not attempt to bypass anything or crawl beyond a couple of well-known pages.
/// </summary>
public sealed partial class EmailDiscoveryService : IEmailDiscoveryService
{
    private static readonly string[] ContactPaths = { "", "contact", "contact-us", "about" };

    private static readonly string[] IgnoredDomainFragments =
    {
        "sentry.io", "wixpress.com", "example.com", "godaddy.com", "schema.org",
        "w3.org", "gstatic.com", "googleapis.com", "cloudflare.com", "yourdomain.com",
    };

    private static readonly string[] IgnoredExtensions =
    {
        ".png", ".jpg", ".jpeg", ".gif", ".svg", ".webp", ".css", ".js",
    };

    private const int MaxConcurrency = 5;

    private readonly HttpClient _httpClient;

    public EmailDiscoveryService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task DiscoverEmailsAsync(IReadOnlyList<Lead> leads, IProgress<string>? progress, CancellationToken cancellationToken)
    {
        var candidates = leads.Where(l => !string.IsNullOrWhiteSpace(l.Website)).ToList();
        if (candidates.Count == 0)
        {
            return;
        }

        using var throttle = new SemaphoreSlim(MaxConcurrency);
        var completed = 0;

        var tasks = candidates.Select(async lead =>
        {
            await throttle.WaitAsync(cancellationToken);
            try
            {
                lead.Email = await TryFindEmailAsync(lead.Website, cancellationToken);
            }
            catch
            {
                // Best-effort: leave the email blank on any failure for this lead.
            }
            finally
            {
                var done = Interlocked.Increment(ref completed);
                progress?.Report($"Looking up emails... ({done}/{candidates.Count})");
                throttle.Release();
            }
        });

        await Task.WhenAll(tasks);
    }

    private async Task<string> TryFindEmailAsync(string websiteUrl, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(websiteUrl, UriKind.Absolute, out var baseUri))
        {
            return string.Empty;
        }

        foreach (var path in ContactPaths)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var pageUri = new Uri(baseUri, path);
            var html = await FetchPageAsync(pageUri, cancellationToken);
            if (html is null)
            {
                continue;
            }

            var email = ExtractEmail(html);
            if (!string.IsNullOrEmpty(email))
            {
                return email;
            }
        }

        return string.Empty;
    }

    private async Task<string?> FetchPageAsync(Uri uri, CancellationToken cancellationToken)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(8));

            using var response = await _httpClient.GetAsync(uri, cts.Token);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            return await response.Content.ReadAsStringAsync(cts.Token);
        }
        catch
        {
            return null;
        }
    }

    private static string ExtractEmail(string html)
    {
        var matches = EmailRegex().Matches(html);

        foreach (Match match in matches)
        {
            var email = match.Value.Trim().TrimEnd('.', ',');

            if (IgnoredExtensions.Any(ext => email.EndsWith(ext, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            if (IgnoredDomainFragments.Any(fragment => email.Contains(fragment, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            return email;
        }

        return string.Empty;
    }

    [GeneratedRegex(@"[a-zA-Z0-9._%+\-]+@[a-zA-Z0-9.\-]+\.[a-zA-Z]{2,}", RegexOptions.Compiled)]
    private static partial Regex EmailRegex();
}
