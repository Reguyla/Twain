namespace Twain.Core.Parse;

/// <summary>
/// Represents a wikilink target referenced more than
/// once within an article.
/// </summary>
/// <remarks>
/// This model describes duplicate wikilinks without
/// modifying article text or determining whether any
/// individual occurrence should be removed.
/// </remarks>
public sealed class DuplicateWikilinkResult
{
    /// <summary>
    /// Initializes a structured duplicate wikilink result.
    /// </summary>
    /// <param name="targetTitle">
    /// The target title used to group duplicate wikilinks.
    /// </param>
    /// <param name="occurrenceCount">
    /// The total number of occurrences of the target.
    /// </param>
    public DuplicateWikilinkResult(
        string targetTitle,
        int occurrenceCount)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            targetTitle);

        ArgumentOutOfRangeException.ThrowIfLessThan(
            occurrenceCount,
            2);

        TargetTitle = targetTitle;
        OccurrenceCount = occurrenceCount;
    }

    /// <summary>
    /// Gets the target title used to identify
    /// the duplicate wikilinks.
    /// </summary>
    public string TargetTitle { get; }

    /// <summary>
    /// Gets the total number of occurrences
    /// of the target within the article.
    /// </summary>
    public int OccurrenceCount { get; }

    /// <summary>
    /// Gets the number of occurrences beyond
    /// the first occurrence.
    /// </summary>
    /// <remarks>
    /// This count does not indicate that these
    /// occurrences are necessarily inappropriate
    /// or safe to remove.
    /// </remarks>
    public int RedundantOccurrenceCount =>
        OccurrenceCount - 1;
}