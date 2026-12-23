using Twain.Core.Parse.Shared;

namespace Twain.Core.Parse.Templates;

/// <summary>
/// Discovers template occurrences throughout article
/// wikitext without modifying the original text.
/// </summary>
/// <remarks>
/// Repeated template invocations are retained independently.
/// Comments and recognized protected regions are excluded.
/// Nested template discovery is optional.
/// </remarks>
public static class ArticleTemplateScanner
{
    private const int MaximumDiscoveryDepth = 128;

    /// <summary>
    /// Scans article wikitext for top-level
    /// template occurrences.
    /// </summary>
    public static ArticleTemplateScanResult Scan(string text)
    {
        return Scan(text, includeNestedTemplates: false);
    }

    /// <summary>
    /// Scans article wikitext for template occurrences,
    /// optionally including nested templates.
    /// </summary>
    public static ArticleTemplateScanResult Scan(
        string text,
        bool includeNestedTemplates)
    {
        ArgumentNullException.ThrowIfNull(text);

        List<TemplateOccurrence> templates = new();
        List<TemplateDiscovery> discoveries = new();

        int? stoppedAt = null;

        ScanRange(
            0,
            text.Length,
            0,
            null);

        return new ArticleTemplateScanResult(
            templates.AsReadOnly(),
            stoppedAt)
        {
            Discoveries = discoveries.AsReadOnly(),
            IncludesNestedTemplates = includeNestedTemplates
        };

        bool ScanRange(
            int start,
            int end,
            int depth,
            int? parentTemplateStart)
        {
            if (depth > MaximumDiscoveryDepth)
                return Incomplete(start);

            int index = start;

            while (index < end)
            {
                char current = text[index];

                // Ignore comments and recognized
                // protected regions.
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
                            return Incomplete(index);
                        }

                        if (commentEnd > end)
                            return Incomplete(index);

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
                        return Incomplete(index);
                    }

                    if (protectedStatus ==
                        ProtectedRegionScanStatus.Skipped)
                    {
                        if (protectedEnd > end)
                            return Incomplete(index);

                        index = protectedEnd;
                        continue;
                    }
                }

                if (current == '{' &&
                    index + 1 < end &&
                    text[index + 1] == '{')
                {
                    int braceCount = CountOpeningBraces(
                        index,
                        end);

                    // A template argument is not itself
                    // a template invocation.
                    if (braceCount == 3 &&
                        parentTemplateStart.HasValue)
                    {
                        index += 3;
                        continue;
                    }

                    // Standalone arguments and longer
                    // opening sequences remain unsupported.
                    if (braceCount != 2)
                        return Incomplete(index);

                    var template =
                        TemplateOccurrenceParser.Parse(
                            text,
                            index);

                    if (template is null ||
                        template.End > end)
                    {
                        return Incomplete(index);
                    }

                    templates.Add(template);

                    discoveries.Add(
                        new TemplateDiscovery(
                            template,
                            depth,
                            parentTemplateStart));

                    if (includeNestedTemplates)
                    {
                        // Scan the template interior,
                        // excluding its outer brace pairs.
                        if (!ScanRange(
                            template.NameStart,
                            template.ClosingBraceStart,
                            depth + 1,
                            template.Start))
                        {
                            return false;
                        }
                    }

                    index = template.End;
                    continue;
                }

                index++;
            }

            return true;
        }

        int CountOpeningBraces(
            int start,
            int end)
        {
            int index = start;

            while (index < end &&
                   text[index] == '{')
            {
                index++;
            }

            return index - start;
        }

        bool Incomplete(int position)
        {
            stoppedAt ??= position;
            return false;
        }
    }
}