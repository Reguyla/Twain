namespace Twain.Core.Parse.References;

/// <summary>
/// Represents the references and reference-list containers
/// discovered during an article scan.
/// </summary>
public sealed record ArticleReferenceScanResult(
    IReadOnlyList<ReferenceOccurrence> References,
    int? StoppedAt)
{
    /// <summary>
    /// Gets the reference-list containers discovered
    /// throughout the article.
    /// </summary>
    public IReadOnlyList<ReferenceListOccurrence> ReferenceLists
    {
        get;
        init;
    } = Array.Empty<ReferenceListOccurrence>();

    public bool IsComplete => !StoppedAt.HasValue;

    /// <summary>
    /// Finds the reference-list container associated with
    /// the specified reference occurrence.
    /// </summary>
    /// <returns>
    /// The containing reference list, or null when no
    /// containing reference list was discovered.
    /// </returns>
    public ReferenceListOccurrence? GetContainingReferenceList(
        ReferenceOccurrence reference)
    {
        foreach (var referenceList in ReferenceLists)
        {
            if (referenceList.IsSelfClosing)
                continue;

            if (referenceList.References.Contains(reference))
                return referenceList;
        }

        return null;
    }
}