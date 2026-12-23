using Twain.Core.Parse.Shared;

namespace Twain.Core.Parse.References;

/// <summary>
/// Parses complete reference-list occurrences without
/// modifying article wikitext.
/// </summary>
public static class ReferenceListOccurrenceParser
{
    public static ReferenceListOccurrence? Parse(
        string text,
        int startIndex = 0)
    {
        var openingTag = ReferenceListOpeningTagParser.Parse(
            text,
            startIndex);

        if (openingTag is null)
            return null;

        if (openingTag.IsSelfClosing)
        {
            return new ReferenceListOccurrence(
                openingTag,
                openingTag.RawText,
                string.Empty,
                null);
        }

        List<ReferenceOccurrence> references = new();

        int index = openingTag.End;

        while (index < text.Length)
        {
            index = text.IndexOf('<', index);

            if (index < 0)
                return null;

            // Ignore markup inside comments.
            if (text.AsSpan(index).StartsWith(
                "<!--",
                StringComparison.Ordinal))
            {
                int commentEnd = text.IndexOf(
                    "-->",
                    index + 4,
                    StringComparison.Ordinal);

                if (commentEnd < 0)
                    return null;

                index = commentEnd + 3;
                continue;
            }

            // Ignore markup inside protected regions.
            var protectedStatus =
                ProtectedRegionScanner.Skip(
                    text,
                    index,
                    out int protectedEnd);

            if (protectedStatus ==
                ProtectedRegionScanStatus.Incomplete)
            {
                return null;
            }

            if (protectedStatus ==
                ProtectedRegionScanStatus.Skipped)
            {
                index = protectedEnd;
                continue;
            }

            // Identify the closing reference-list tag.
            if (WikitextTagMatcher.IsTagAt(
                text,
                index,
                "</references"))
            {
                int closingEnd =
                    index + "</references".Length;

                while (closingEnd < text.Length &&
                       char.IsWhiteSpace(text[closingEnd]))
                {
                    closingEnd++;
                }

                if (closingEnd >= text.Length ||
                    text[closingEnd] != '>')
                {
                    return null;
                }

                closingEnd++;

                return new ReferenceListOccurrence(
                    openingTag,
                    text.Substring(
                        startIndex,
                        closingEnd - startIndex),
                    text.Substring(
                        openingTag.End,
                        index - openingTag.End),
                    index)
                {
                    References = references.AsReadOnly()
                };
            }

            // Nested reference-list containers are ambiguous.
            if (WikitextTagMatcher.IsTagAt(
                text,
                index,
                "<references"))
            {
                return null;
            }

            // Discover and retain enclosed references.
            if (WikitextTagMatcher.IsTagAt(
                text,
                index,
                "<ref"))
            {
                var reference =
                    ReferenceOccurrenceParser.Parse(
                        text,
                        index);

                if (reference is null)
                    return null;

                references.Add(reference);

                index = reference.End;
                continue;
            }

            index++;
        }

        // No closing reference-list tag was found.
        return null;
    }
}