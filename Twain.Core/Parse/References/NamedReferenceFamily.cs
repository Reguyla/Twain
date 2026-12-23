namespace Twain.Core.Parse.References;

/// <summary>
/// Represents locally discovered occurrences associated
/// with a named reference and explicit reference group.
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
    /// Indicates whether a local definition candidate exists.
    /// </summary>
    public bool HasLocalDefinitionCandidate =>
        DefinitionCandidates.Count > 0;

    /// <summary>
    /// Indicates whether multiple local definition candidates exist.
    /// </summary>
    public bool HasMultipleDefinitionCandidates =>
        DefinitionCandidates.Count > 1;

    /// <summary>
    /// Indicates whether the family contains sub-references.
    /// </summary>
    public bool HasSubReferences =>
        SubReferences.Count > 0;

    /// <summary>
    /// Indicates whether the family contains reuse candidates
    /// without a locally discovered definition candidate.
    /// </summary>
    /// <remarks>
    /// This does not necessarily indicate an invalid reference.
    /// Definitions may originate from transcluded content.
    /// </remarks>
    public bool HasReuseWithoutLocalDefinition =>
        !HasLocalDefinitionCandidate &&
        ReuseCandidates.Count > 0;

    /// <summary>
    /// Indicates whether all local definition candidates
    /// contain identical reference content.
    /// </summary>
    /// <remarks>
    /// This is an exact content comparison, not a determination
    /// that the references can safely be consolidated.
    /// </remarks>
    public bool HasIdenticalDefinitionCandidates =>
        HasMultipleDefinitionCandidates &&
        DefinitionCandidates
            .Select(r => r.Occurrence.Content)
            .Distinct(StringComparer.Ordinal)
            .Count() == 1;

    /// <summary>
    /// Indicates whether local definition candidates contain
    /// different reference content.
    /// </summary>
    /// <remarks>
    /// Differences may be meaningful or purely formatting-related.
    /// Further analysis is required before modifying the references.
    /// </remarks>
    public bool HasPotentiallyConflictingDefinitions =>
        HasMultipleDefinitionCandidates &&
        !HasIdenticalDefinitionCandidates;
}