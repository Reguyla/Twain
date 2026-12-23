using Twain.Core.Parse.Shared;

namespace Twain.Core.Parse.Templates;

/// <summary>
/// Discovers top-level template occurrences throughout
/// article wikitext without modifying the original text.
/// </summary>
/// <remarks>
/// Repeated template invocations are retained independently.
/// Comments and recognized protected regions are excluded.
/// Nested template discovery is handled separately.
/// </remarks>
public static class ArticleTemplateScanner
{
    /// <summary>
    /// Scans article wikitext for template occurrences.
    /// </summary>
    public static ArticleTemplateScanResult Scan(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        List<TemplateOccurrence> templates = new();

        int index = 0;

        while (index < text.Length)
        {
            char current = text[index];

            // Ignore templates inside comments and
            // recognized protected regions.
            if (current == '<')
            {
                if (WikitextCommentScanner.IsCommentAt(
                    text,
                    index))
                {
                    if (!WikitextCommentScanner.TrySkip(
                        text,
                        index,
                        out int commentEnd))
                    {
                        return Incomplete();
                    }

                    index = commentEnd;
                    continue;
                }

                var protectedStatus =
                    ProtectedRegionScanner.Skip(
                        text,
                        index,
                        out int protectedEnd);

                if (protectedStatus ==
                    ProtectedRegionScanStatus.Incomplete)
                {
                    return Incomplete();
                }

                if (protectedStatus ==
                    ProtectedRegionScanStatus.Skipped)
                {
                    index = protectedEnd;
                    continue;
                }
            }

            // Discover template opening delimiters.
            if (current == '{' &&
                text.AsSpan(index).StartsWith(
                    "{{",
                    StringComparison.Ordinal))
            {
                // Standalone template arguments and
                // ambiguous opening brace sequences
                // require additional structural handling.
                if (text.AsSpan(index).StartsWith(
                    "{{{",
                    StringComparison.Ordinal))
                {
                    return Incomplete();
                }

                var template =
                    TemplateOccurrenceParser.Parse(
                        text,
                        index);

                if (template is null)
                    return Incomplete();

                templates.Add(template);

                // Advance past the complete occurrence.
                // Nested occurrences will be discovered
                // during a subsequent enhancement.
                index = template.End;
                continue;
            }

            index++;
        }

        return new ArticleTemplateScanResult(
            templates.AsReadOnly(),
            null);

        ArticleTemplateScanResult Incomplete()
        {
            return new ArticleTemplateScanResult(
                templates.AsReadOnly(),
                index);
        }
    }
}