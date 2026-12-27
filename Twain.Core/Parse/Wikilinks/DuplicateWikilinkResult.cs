namespace Twain.Core.Parse.Wikilinks;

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
    /// Initializes a duplicate wikilink result when only
    /// the target title and occurrence count are available.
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
    /// Initializes a duplicate wikilink result containing
    /// the individual structured wikilink occurrences.
    /// </summary>
    /// <param name="targetTitle">
    /// The target title used to group duplicate wikilinks.
    /// </param>
    /// <param name="occurrences">
    /// The individual occurrences of the duplicate target.
    /// </param>
    /// <remarks>
    /// Occurrences are copied and ordered by their original
    /// starting positions.
    /// </remarks>
    public DuplicateWikilinkResult(
        string targetTitle,
        IEnumerable<WikilinkOccurrence> occurrences)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            targetTitle);

        ArgumentNullException.ThrowIfNull(occurrences);

        List<WikilinkOccurrence> orderedOccurrences = new();

        foreach (WikilinkOccurrence occurrence in occurrences)
        {
            if (occurrence is null)
            {
                throw new ArgumentException(
                    "Occurrences cannot contain null entries.",
                    nameof(occurrences));
            }

            orderedOccurrences.Add(occurrence);
        }

        if (orderedOccurrences.Count < 2)
        {
            throw new ArgumentException(
                "At least two occurrences are required.",
                nameof(occurrences));
        }

        orderedOccurrences.Sort(
            (left, right) =>
                left.StartIndex.CompareTo(right.StartIndex));

        TargetTitle = targetTitle;
        OccurrenceCount = orderedOccurrences.Count;
        Occurrences = orderedOccurrences.AsReadOnly();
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
    /// Gets the individual structured wikilink occurrences,
    /// ordered by their original starting positions.
    /// </summary>
    /// <remarks>
    /// This collection is empty when the result was
    /// constructed using only an occurrence count.
    /// </remarks>
    public IReadOnlyList<WikilinkOccurrence> Occurrences
    {
        get;
    } = Array.Empty<WikilinkOccurrence>();

    /// <summary>
    /// Gets whether individual structured occurrences
    /// are available for this result.
    /// </summary>
    public bool HasOccurrenceDetails =>
        Occurrences.Count > 0;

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