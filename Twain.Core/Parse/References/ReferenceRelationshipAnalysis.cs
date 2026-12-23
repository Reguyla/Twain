namespace Twain.Core.Parse.References;

/// <summary>
/// Contains the locally analyzed relationships between
/// reference occurrences within an article.
/// </summary>
public sealed record ReferenceRelationshipAnalysis(
    ArticleReferenceAnalysis SourceAnalysis,
    IReadOnlyList<NamedReferenceFamily> Families,
    IReadOnlyList<AnalyzedReference> UnresolvedReferences)
{
    public bool IsComplete => SourceAnalysis.IsComplete;
}