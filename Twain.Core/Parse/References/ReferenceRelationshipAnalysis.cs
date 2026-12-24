namespace Twain.Core.Parse.References;

/// <summary>
/// Represents the locally discovered relationships
/// between named article references.
/// </summary>
public sealed record ReferenceRelationshipAnalysis(
    ArticleReferenceAnalysis SourceAnalysis,
    IReadOnlyList<NamedReferenceFamily> Families,
    IReadOnlyList<AnalyzedReference> UnresolvedReferences)
{
    /// <summary>
    /// Indicates whether the requested source analysis
    /// completed successfully.
    /// </summary>
    public bool IsComplete =>
        SourceAnalysis.IsComplete &&
        (!SourceAnalysis.IncludesTemplateAnalysis ||
         SourceAnalysis.IsUnifiedAnalysisComplete);

    public bool IncludesTemplateAnalysis =>
        SourceAnalysis.IncludesTemplateAnalysis;

    public bool HasUnresolvedReferences =>
        UnresolvedReferences.Count > 0;

    public bool HasFamilies =>
        Families.Count > 0;
}