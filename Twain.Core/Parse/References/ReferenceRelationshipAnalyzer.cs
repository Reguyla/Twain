namespace Twain.Core.Parse.References;

/// <summary>
/// Groups locally discovered named reference occurrences
/// without modifying article wikitext.
/// </summary>
public static class ReferenceRelationshipAnalyzer
{
    public static ReferenceRelationshipAnalysis Analyze(
        ArticleReferenceAnalysis analysis)
    {
        List<AnalyzedReference> eligible = new();
        List<AnalyzedReference> unresolved = new();

        foreach (var reference in analysis.References)
        {
            // Preserve ambiguous or unsupported references
            // for subsequent analysis.
            if (reference.HasDuplicateAttributes ||
                reference.HasUnknownAttributes ||
                reference.Follow is not null)
            {
                unresolved.Add(reference);
                continue;
            }

            // Sub-references require an identifiable name.
            if (reference.Name is null)
            {
                if (reference.Details is not null)
                    unresolved.Add(reference);

                continue;
            }

            if (string.IsNullOrWhiteSpace(reference.Name))
            {
                unresolved.Add(reference);
                continue;
            }

            eligible.Add(reference);
        }

        List<NamedReferenceFamily> families = new();

        foreach (var group in eligible.GroupBy(
            r => (Name: r.Name!, Group: r.ExplicitGroup)))
        {
            var occurrences = group.ToList();

            var definitions = occurrences
                .Where(IsDefinitionCandidate)
                .ToList();

            var reuses = occurrences
                .Where(r => !IsDefinitionCandidate(r))
                .ToList();

            var subReferences = occurrences
                .Where(r => r.Details is not null)
                .ToList();

            families.Add(new NamedReferenceFamily(
                group.Key.Name,
                group.Key.Group,
                occurrences.AsReadOnly(),
                definitions.AsReadOnly(),
                reuses.AsReadOnly(),
                subReferences.AsReadOnly()));
        }

        return new ReferenceRelationshipAnalysis(
            analysis,
            families.AsReadOnly(),
            unresolved.AsReadOnly());
    }

    private static bool IsDefinitionCandidate(
        AnalyzedReference reference)
    {
        return !reference.IsSelfClosing &&
               !string.IsNullOrWhiteSpace(
                   reference.Occurrence.Content);
    }
}