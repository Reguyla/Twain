using Twain.Core.Parse.Shared;

namespace Twain.Core.Parse.References;

/// <summary>
/// Discovers reference occurrences and reference-list
/// containers throughout article wikitext without
/// modifying the article.
/// </summary>
public static class ArticleReferenceScanner
{
    public static ArticleReferenceScanResult Scan(string text)
    {
        List<ReferenceOccurrence> references = new();
        List<ReferenceListOccurrence> referenceLists = new();

        int index = 0;

        while ((index = text.IndexOf('<', index)) >= 0)
        {
            // Ignore references inside HTML comments.
            if (text.AsSpan(index).StartsWith(
                "<!--",
                StringComparison.Ordinal))
            {
                int commentEnd = text.IndexOf(
                    "-->",
                    index + 4,
                    StringComparison.Ordinal);

                if (commentEnd < 0)
                    return Incomplete();

                index = commentEnd + 3;
                continue;
            }

            // Ignore references inside protected regions.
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

            // Discover complete reference-list containers.
            if (WikitextTagMatcher.IsTagAt(
                text,
                index,
                "<references"))
            {
                var referenceList =
                    ReferenceListOccurrenceParser.Parse(
                        text,
                        index);

                if (referenceList is null)
                    return Incomplete();

                referenceLists.Add(referenceList);

                // Reuse the enclosed references already
                // discovered by the reference-list parser.
                references.AddRange(referenceList.References);

                index = referenceList.End;
                continue;
            }

            // Discover references outside reference lists.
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
                    return Incomplete();

                references.Add(reference);

                index = reference.End;
                continue;
            }

            // An unmatched reference-list closing tag
            // indicates ambiguous reference-list structure.
            if (WikitextTagMatcher.IsTagAt(
                text,
                index,
                "</references"))
            {
                return Incomplete();
            }

            index++;
        }

        return new ArticleReferenceScanResult(
            references.AsReadOnly(),
            null)
        {
            ReferenceLists = referenceLists.AsReadOnly()
        };

        ArticleReferenceScanResult Incomplete()
        {
            return new ArticleReferenceScanResult(
                references.AsReadOnly(),
                index)
            {
                ReferenceLists = referenceLists.AsReadOnly()
            };
        }
    }
}