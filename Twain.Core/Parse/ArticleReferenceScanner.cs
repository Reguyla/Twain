namespace Twain.Core.Parse;

/// <summary>
/// Discovers reference occurrences throughout article wikitext
/// without modifying the article.
/// </summary>
public static class ArticleReferenceScanner
{
    public static ArticleReferenceScanResult Scan(string text)
    {
        List<ReferenceOccurrence> references = new();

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

            if (ReferenceOccurrenceParser.IsTagAt(
                text, index, "<ref"))
            {
                var reference = ReferenceOccurrenceParser.Parse(
                    text,
                    index);

                if (reference is null)
                    return Incomplete();

                references.Add(reference);

                index = reference.End;
                continue;
            }

            // Stop at protected markup until dedicated
            // protected-region handling is implemented.
            if (ReferenceOccurrenceParser.IsTagAt(text, index, "<nowiki") ||
                ReferenceOccurrenceParser.IsTagAt(text, index, "<pre") ||
                ReferenceOccurrenceParser.IsTagAt(text, index, "<source") ||
                ReferenceOccurrenceParser.IsTagAt(text, index, "<syntaxhighlight"))
            {
                return Incomplete();
            }

            index++;
        }

        return new ArticleReferenceScanResult(
            references.AsReadOnly(),
            null);

        ArticleReferenceScanResult Incomplete()
        {
            return new ArticleReferenceScanResult(
                references.AsReadOnly(),
                index);
        }
    }
}