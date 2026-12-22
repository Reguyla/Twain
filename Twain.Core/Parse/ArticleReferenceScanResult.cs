namespace Twain.Core.Parse;

/// <summary>
/// Represents the references discovered during an article scan.
/// </summary>
public sealed record ArticleReferenceScanResult(
    IReadOnlyList<ReferenceOccurrence> References,
    int? StoppedAt)
{
    public bool IsComplete => !StoppedAt.HasValue;
}