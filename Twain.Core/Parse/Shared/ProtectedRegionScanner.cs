namespace Twain.Core.Parse.Shared;

/// <summary>
/// Identifies and skips supported protected regions
/// within wikitext.
/// </summary>
/// <remarks>
/// Protected content is preserved without interpreting
/// its internal markup.
/// </remarks>
internal static class ProtectedRegionScanner
{
    private static readonly string[] ProtectedTags =
    [
        "nowiki",
        "pre",
        "source",
        "syntaxhighlight"
    ];

    public static ProtectedRegionScanStatus Skip(
        string text,
        int start,
        out int end)
    {
        end = start;

        foreach (string tagName in ProtectedTags)
        {
            string openingPrefix = "<" + tagName;

            if (!WikitextTagMatcher.IsTagAt(
                text, start, openingPrefix))
            {
                continue;
            }

            int openingEnd = FindOpeningTagEnd(
                text,
                start + openingPrefix.Length);

            if (openingEnd < 0)
                return ProtectedRegionScanStatus.Incomplete;

            // Handle self-closing protected tags.
            if (text[openingEnd - 1] == '/')
            {
                end = openingEnd + 1;
                return ProtectedRegionScanStatus.Skipped;
            }

            string closingPrefix = "</" + tagName;
            int searchIndex = openingEnd + 1;

            while ((searchIndex = text.IndexOf(
                closingPrefix,
                searchIndex,
                StringComparison.OrdinalIgnoreCase)) >= 0)
            {
                int closingStart = searchIndex;
                searchIndex += closingPrefix.Length;

                if (!WikitextTagMatcher.IsTagAt(
                    text, closingStart, closingPrefix))
                {
                    continue;
                }

                int closingEnd = searchIndex;

                while (closingEnd < text.Length &&
                       char.IsWhiteSpace(text[closingEnd]))
                {
                    closingEnd++;
                }

                if (closingEnd < text.Length &&
                    text[closingEnd] == '>')
                {
                    end = closingEnd + 1;
                    return ProtectedRegionScanStatus.Skipped;
                }
            }

            return ProtectedRegionScanStatus.Incomplete;
        }

        return ProtectedRegionScanStatus.NotProtected;
    }

    private static int FindOpeningTagEnd(
        string text,
        int index)
    {
        char? quote = null;

        while (index < text.Length)
        {
            char current = text[index];

            if (quote.HasValue)
            {
                if (current == quote.Value)
                    quote = null;
            }
            else if (current is '"' or '\'')
            {
                quote = current;
            }
            else if (current == '>')
            {
                return index;
            }
            else if (current == '<')
            {
                return -1;
            }

            index++;
        }

        return -1;
    }
}