namespace Twain.Core.Parse.References;

/// <summary>
/// Represents a family of locally discovered named
/// references sharing a candidate effective group.
/// </summary>
public sealed record NamedReferenceFamily(
    string Name,
    string? ExplicitGroup,
    IReadOnlyList<AnalyzedReference> Occurrences,
    IReadOnlyList<AnalyzedReference> DefinitionCandidates,
    IReadOnlyList<AnalyzedReference> ReuseCandidates,
    IReadOnlyList<AnalyzedReference> SubReferences)
{
    /// <summary>
    /// Returns the effective group used to identify
    /// this reference family.
    /// </summary>
    /// <remarks>
    /// ExplicitGroup is retained as a compatibility
    /// property until the reference model cleanup.
    /// </remarks>
    public string? EffectiveGroup =>
        ExplicitGroup;

    public bool IsDefaultGroup =>
        string.IsNullOrEmpty(EffectiveGroup);

    public bool HasLocalDefinitionCandidate =>
        DefinitionCandidates.Count > 0;

    public bool HasMultipleDefinitionCandidates =>
        DefinitionCandidates.Count > 1;

    public bool HasSubReferences =>
        SubReferences.Count > 0;

    public bool HasReuseWithoutLocalDefinition =>
        !HasLocalDefinitionCandidate &&
        ReuseCandidates.Count > 0;

    public bool HasIdenticalDefinitionCandidates =>
        HasMultipleDefinitionCandidates &&
        DefinitionCandidates
            .Select(reference =>
                reference.Occurrence.Content)
            .Distinct(StringComparer.Ordinal)
            .Count() == 1;

    public bool HasPotentiallyConflictingDefinitions =>
        HasMultipleDefinitionCandidates &&
        !HasIdenticalDefinitionCandidates;
}