using Markdig;

namespace LeadFinder.Core.Services;

/// <summary>
/// Converts a generated proposal (Markdown, including tables) into a self-contained HTML email
/// body — inline styles only, since most email clients strip external stylesheets.
/// </summary>
public static class ProposalMarkdownRenderer
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().UseAdvancedExtensions().Build();

    private const string HtmlTemplate = """
        <!DOCTYPE html>
        <html>
        <head>
        <meta charset="utf-8" />
        <style>
            body { font-family: 'Segoe UI', Arial, sans-serif; color: #1f2937; line-height: 1.6; max-width: 720px; margin: 0 auto; padding: 24px; }
            h1, h2, h3 { color: #1E3A5F; }
            table { border-collapse: collapse; width: 100%; margin: 12px 0; }
            th, td { border: 1px solid #D9DFE7; padding: 8px 10px; text-align: left; font-size: 14px; vertical-align: top; }
            th { background-color: #1E3A5F; color: #ffffff; }
            a { color: #1D6FB8; }
            hr { border: none; border-top: 1px solid #D9DFE7; margin: 24px 0; }
        </style>
        </head>
        <body>
        %%BODY%%
        </body>
        </html>
        """;

    public static string ToHtmlEmail(string markdown)
    {
        var bodyHtml = Markdown.ToHtml(markdown, Pipeline);
        return HtmlTemplate.Replace("%%BODY%%", bodyHtml);
    }
}
