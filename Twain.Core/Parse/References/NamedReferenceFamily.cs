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
    public bool HasLocalDefinitionCandidate =>
        DefinitionCandidates.Count > 0;
}