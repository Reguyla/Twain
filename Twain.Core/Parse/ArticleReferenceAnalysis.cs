namespace Twain.Core.Parse;

/// <summary>
/// Contains the reference analysis results for an article.
/// </summary>
public sealed record ArticleReferenceAnalysis(
    ArticleReferenceScanResult ScanResult,
    IReadOnlyList<AnalyzedReference> References)
{
    public bool IsComplete => ScanResult.IsComplete;
}