using Twain.Core.Parse.Templates;

namespace Twain.Core.Parse.References;

/// <summary>
/// Represents the discovery and analysis of recognized
/// template-based reference lists.
/// </summary>
public sealed record ReferenceListTemplateAnalysis(
    ArticleTemplateScanResult SourceScan,
    IReadOnlyList<AnalyzedReferenceListTemplate> ReferenceLists)
{
    public bool IsComplete =>
        SourceScan.IsComplete &&
        SourceScan.IncludesNestedTemplates;

    public bool HasReferenceLists =>
        ReferenceLists.Count > 0;

    public bool HasAmbiguousReferenceLists =>
        ReferenceLists.Any(
            referenceList =>
                referenceList.HasAmbiguousParameters);
}