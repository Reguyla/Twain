namespace Twain.Core.Parse.References;

/// <summary>
/// Analyzes reference attributes and occurrences without
/// modifying article wikitext.
/// </summary>
public static class ArticleReferenceAnalyzer
{
    private static readonly HashSet<string> KnownAttributes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "name",
            "group",
            "details",
            "follow",
            "dir"
        };

    public static ArticleReferenceAnalysis Analyze(string text)
    {
        var scanResult = ArticleReferenceScanner.Scan(text);

        List<AnalyzedReference> references = new();

        foreach (var occurrence in scanResult.References)
        {
            references.Add(AnalyzeOccurrence(occurrence));
        }

        return new ArticleReferenceAnalysis(
            scanResult,
            references.AsReadOnly());
    }

    private static AnalyzedReference AnalyzeOccurrence(
        ReferenceOccurrence occurrence)
    {
        var attributes = occurrence.OpeningTag.Attributes
            .GroupBy(a => a.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => g.ToArray(),
                StringComparer.OrdinalIgnoreCase);

        var unknownAttributes = occurrence.OpeningTag.Attributes
            .Where(a => !KnownAttributes.Contains(a.Name))
            .ToList();

        var duplicateAttributeNames = attributes
            .Where(a => a.Value.Length > 1)
            .Select(a => a.Key)
            .ToList();

        return new AnalyzedReference(
            occurrence,
            GetUniqueValue("name"),
            GetUniqueValue("group"),
            GetUniqueValue("details"),
            GetUniqueValue("follow"),
            GetUniqueValue("dir"),
            unknownAttributes.AsReadOnly(),
            duplicateAttributeNames.AsReadOnly());

        string? GetUniqueValue(string name)
        {
            if (attributes.TryGetValue(name, out var matches) &&
                matches.Length == 1)
            {
                return matches[0].Value;
            }

            return null;
        }
    }
}