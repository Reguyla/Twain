namespace Twain.Core.Parse.References;

/// <summary>
/// Provides non-destructive analysis of article references.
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

    /// <summary>
    /// Performs reference analysis without template-based
    /// reference-list discovery.
    /// </summary>
    public static ArticleReferenceAnalysis Analyze(
        string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var scanResult =
            ArticleReferenceScanner.Scan(text);

        return AnalyzeScan(
            scanResult,
            templateAnalysis: null);
    }

    /// <summary>
    /// Performs expanded reference analysis, including
    /// recognized template-based reference-list containers.
    /// </summary>
    /// <remarks>
    /// This method does not modify article text.
    /// Template recognition and group resolution describe
    /// local source-level candidates, not verified
    /// server-side expansion behavior.
    /// </remarks>
    public static ArticleReferenceAnalysis AnalyzeUnified(
        string text,
        ReferenceListTemplateOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(text);

        var templateAnalysis =
            ReferenceTemplateAssociationAnalyzer.Analyze(
                text,
                options);

        return AnalyzeScan(
            templateAnalysis.ReferenceScan,
            templateAnalysis);
    }

    private static ArticleReferenceAnalysis AnalyzeScan(
        ArticleReferenceScanResult scanResult,
        ReferenceTemplateAssociationAnalysis? templateAnalysis)
    {
        List<AnalyzedReference> references = new();

        foreach (var occurrence in scanResult.References)
        {
            var containingList =
                scanResult.GetContainingReferenceList(
                    occurrence);

            var reference =
                AnalyzeOccurrence(
                    occurrence,
                    containingList);

            if (templateAnalysis is not null)
            {
                var resolution =
                    ReferenceTemplateGroupResolver.Resolve(
                        occurrence,
                        templateAnalysis);

                reference = reference with
                {
                    TemplateGroupResolution = resolution
                };
            }

            references.Add(reference);
        }

        return new ArticleReferenceAnalysis(
            scanResult,
            references.AsReadOnly())
        {
            TemplateAssociationAnalysis = templateAnalysis
        };
    }

    private static AnalyzedReference AnalyzeOccurrence(
        ReferenceOccurrence occurrence,
        ReferenceListOccurrence? containingList)
    {
        var attributes =
            occurrence.OpeningTag.Attributes;

        var attributeGroups =
            attributes
                .GroupBy(
                    attribute => attribute.Name,
                    StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    group => group.Key,
                    group => group.ToList(),
                    StringComparer.OrdinalIgnoreCase);

        var unknownAttributes =
            attributes
                .Where(attribute =>
                    !KnownAttributes.Contains(
                        attribute.Name))
                .ToList()
                .AsReadOnly();

        var duplicateAttributeNames =
            attributeGroups
                .Where(group => group.Value.Count > 1)
                .Select(group => group.Key)
                .ToList()
                .AsReadOnly();

        string? explicitGroup =
            GetUniqueValue("group");

        string? inheritedGroup = null;

        bool hasAmbiguousGroup =
            attributeGroups.TryGetValue(
                "group",
                out var explicitGroupAttributes) &&
            explicitGroupAttributes.Count > 1;

        if (containingList is not null)
        {
            var inheritedGroupAttributes =
                containingList.OpeningTag.Attributes
                    .Where(attribute =>
                        string.Equals(
                            attribute.Name,
                            "group",
                            StringComparison.OrdinalIgnoreCase))
                    .ToList();

            if (inheritedGroupAttributes.Count == 1)
            {
                inheritedGroup =
                    inheritedGroupAttributes[0].Value;
            }
            else if (inheritedGroupAttributes.Count > 1)
            {
                hasAmbiguousGroup = true;
            }

            if (explicitGroup is not null &&
                inheritedGroup is not null &&
                !string.Equals(
                    explicitGroup,
                    inheritedGroup,
                    StringComparison.Ordinal))
            {
                hasAmbiguousGroup = true;
            }

            if (!string.IsNullOrEmpty(explicitGroup) &&
                inheritedGroupAttributes.Count == 0)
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
            unknownAttributes,
            duplicateAttributeNames)
        {
            ContainingReferenceList = containingList,
            InheritedGroup = inheritedGroup,
            HasAmbiguousGroup = hasAmbiguousGroup
        };

        string? GetUniqueValue(string name)
        {
            if (!attributeGroups.TryGetValue(
                    name,
                    out var matches))
            {
                return null;
            }

            return matches.Count == 1
                ? matches[0].Value
                : null;
        }
    }
}