namespace Twain.Core.Parse.References;

/// <summary>
/// Reads an individual reference occurrence without
/// modifying the original wikitext.
/// </summary>
public static class ReferenceOccurrenceParser
{
    public static ReferenceOccurrence? Parse(
        string text,
        int startIndex = 0)
    {
        var openingTag = ReferenceOpeningTagParser.Parse(
            text,
            startIndex);

        if (openingTag is null)
            return null;

        if (openingTag.IsSelfClosing)
        {
            return new ReferenceOccurrence(
                openingTag,
                openingTag.RawText,
                string.Empty,
                null);
        }

        int searchIndex = openingTag.End;

        while ((searchIndex = text.IndexOf('<', searchIndex)) >= 0)
        {
            int tagStart = searchIndex++;

            // Ignore closing-tag examples inside HTML comments.
            if (text.AsSpan(tagStart).StartsWith(
                "<!--",
                StringComparison.Ordinal))
            {
                int commentEnd = text.IndexOf(
                    "-->",
                    tagStart + 4,
                    StringComparison.Ordinal);

                if (commentEnd < 0)
                    return null;

                searchIndex = commentEnd + 3;
                continue;
            }

            if (IsTagAt(text, tagStart, "</ref"))
            {
                int end = tagStart + 5;

                while (end < text.Length &&
                       char.IsWhiteSpace(text[end]))
                {
                    end++;
                }

                if (end >= text.Length || text[end] != '>')
                    return null;

                end++;

                return new ReferenceOccurrence(
                    openingTag,
                    text.Substring(startIndex, end - startIndex),
                    text.Substring(
                        openingTag.End,
                        tagStart - openingTag.End),
                    tagStart);
            }

            // Do not attempt to interpret ambiguous nested references.
            if (IsTagAt(text, tagStart, "<ref"))
                return null;

            // Skip protected regions without interpreting their contents.
            var protectedStatus = ReferenceProtectedRegionScanner.Skip(
                text,
                tagStart,
                out int protectedEnd);

            if (protectedStatus == ProtectedRegionScanStatus.Incomplete)
                return null;

            if (protectedStatus == ProtectedRegionScanStatus.Skipped)
            {
                searchIndex = protectedEnd;
                continue;
            }
        }

        // No matching closing tag was found.
        return null;
    }

    internal static bool IsTagAt(
        string text,
        int index,
        string prefix)
    {
        if (!text.AsSpan(index).StartsWith(
            prefix,
            StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        int end = index + prefix.Length;

        return end == text.Length ||
               char.IsWhiteSpace(text[end]) ||
               text[end] is '>' or '/';
    }
}