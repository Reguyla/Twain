namespace Twain.Core.Parse.References;

/// <summary>
/// Analyzes reference attributes, occurrences and structural
/// context without modifying article wikitext.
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
            var containingReferenceList =
                scanResult.GetContainingReferenceList(occurrence);

            references.Add(
                AnalyzeOccurrence(
                    occurrence,
                    containingReferenceList));
        }

        return new ArticleReferenceAnalysis(
            scanResult,
            references.AsReadOnly());
    }

    private static AnalyzedReference AnalyzeOccurrence(
        ReferenceOccurrence occurrence,
        ReferenceListOccurrence? containingReferenceList)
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

        string? explicitGroup = GetUniqueValue("group");

        string? inheritedGroup = null;

        bool hasAmbiguousGroup =
            attributes.TryGetValue("group", out var explicitGroups) &&
            explicitGroups.Length > 1;

        if (containingReferenceList is not null)
        {
            var inheritedGroups =
                containingReferenceList.OpeningTag.Attributes
                    .Where(a => a.Name.Equals(
                        "group",
                        StringComparison.OrdinalIgnoreCase))
                    .ToArray();

            if (inheritedGroups.Length == 1)
            {
                inheritedGroup = inheritedGroups[0].Value;
            }
            else if (inheritedGroups.Length > 1)
            {
                hasAmbiguousGroup = true;
            }

            // Do not assume which group takes precedence
            // when explicit and inherited groups conflict.
            if (explicitGroup is not null &&
                inheritedGroup is not null &&
                !string.Equals(
                    explicitGroup,
                    inheritedGroup,
                    StringComparison.Ordinal))
            {
                hasAmbiguousGroup = true;
            }

            // An explicitly grouped reference inside a
            // default-group list also requires further analysis.
            if (!string.IsNullOrEmpty(explicitGroup) &&
                inheritedGroups.Length == 0)
            {
                hasAmbiguousGroup = true;
            }
        }

        return new AnalyzedReference(
            occurrence,
            GetUniqueValue("name"),
            explicitGroup,
            GetUniqueValue("details"),
            GetUniqueValue("follow"),
            GetUniqueValue("dir"),
            unknownAttributes.AsReadOnly(),
            duplicateAttributeNames.AsReadOnly())
        {
            ContainingReferenceList = containingReferenceList,
            InheritedGroup = inheritedGroup,
            HasAmbiguousGroup = hasAmbiguousGroup
        };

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