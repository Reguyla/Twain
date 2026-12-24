namespace Twain.Core.Parse.References;

/// <summary>
/// Provides non-destructive relationship analysis
/// between named reference occurrences.
/// </summary>
/// <remarks>
/// Relationships represent locally discovered candidates.
/// They do not establish server-side reference identity
/// or authorize automatic reference modifications.
/// </remarks>
public static class ReferenceRelationshipAnalyzer
{
    public static ReferenceRelationshipAnalysis Analyze(
        ArticleReferenceAnalysis analysis)
    {
        ArgumentNullException.ThrowIfNull(analysis);

        List<AnalyzedReference> eligibleReferences = new();
        List<AnalyzedReference> unresolvedReferences = new();

        foreach (var reference in analysis.References)
        {
            // Preserve references whose attributes or
            // effective group cannot be interpreted safely.
            if (reference.HasDuplicateAttributes ||
                reference.HasUnknownAttributes ||
                reference.HasUnresolvedGroup ||
                reference.Follow is not null)
            {
                unresolvedReferences.Add(reference);
                continue;
            }

            // Ordinary unnamed references do not belong
            // to a named reference family.
            if (reference.Name is null)
            {
                if (reference.Details is not null)
                {
                    unresolvedReferences.Add(reference);
                }

                continue;
            }

            if (string.IsNullOrWhiteSpace(reference.Name))
            {
                unresolvedReferences.Add(reference);
                continue;
            }

            eligibleReferences.Add(reference);
        }

        List<NamedReferenceFamily> families = new();

        var groupedReferences =
            eligibleReferences.GroupBy(reference =>
                (
                    Name: reference.Name!,
                    Group: GetRelationshipGroup(reference)
                ));

        foreach (var group in groupedReferences)
        {
            var occurrences =
                group.ToList().AsReadOnly();

            var definitionCandidates =
                occurrences
                    .Where(IsDefinitionCandidate)
                    .ToList()
                    .AsReadOnly();

            var reuseCandidates =
                occurrences
                    .Where(reference =>
                        !IsDefinitionCandidate(reference))
                    .ToList()
                    .AsReadOnly();

            var subReferences =
                occurrences
                    .Where(reference =>
                        reference.Details is not null)
                    .ToList()
                    .AsReadOnly();

            families.Add(
                new NamedReferenceFamily(
                    group.Key.Name,
                    group.Key.Group,
                    occurrences,
                    definitionCandidates,
                    reuseCandidates,
                    subReferences));
        }

        return new ReferenceRelationshipAnalysis(
            analysis,
            families.AsReadOnly(),
            unresolvedReferences.AsReadOnly());
    }

    /// <summary>
    /// Returns the locally determined group used for
    /// reference family identification.
    /// </summary>
    private static string? GetRelationshipGroup(
        AnalyzedReference reference)
    {
        string? group = reference.EffectiveGroup;

        // Treat an explicitly empty group and an
        // unspecified group as default-group candidates.
        return string.IsNullOrEmpty(group)
            ? null
            : group;
    }

    /// <summary>
    /// Determines whether a reference contains a
    /// candidate local definition.
    /// </summary>
    private static bool IsDefinitionCandidate(
        AnalyzedReference reference)
    {
        return !reference.IsSelfClosing &&
               !string.IsNullOrWhiteSpace(
                   reference.Occurrence.Content);
    }
}