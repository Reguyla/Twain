using System;

namespace Twain.UI.Wikilinks;

/// <summary>
/// Represents a duplicate wikilink target detected
/// in the current article.
/// </summary>
public sealed class DuplicateWikilinkItem
{
    /// <summary>
    /// Initializes a duplicate wikilink item.
    /// </summary>
    /// <param name="targetTitle">
    /// The target page title of the wikilink.
    /// </param>
    /// <param name="occurrenceCount">
    /// The total number of occurrences of the wikilink.
    /// </param>
    public DuplicateWikilinkItem(
        string targetTitle,
        int occurrenceCount)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(targetTitle);

        ArgumentOutOfRangeException.ThrowIfLessThan(
            occurrenceCount, 2);

        TargetTitle = targetTitle;
        OccurrenceCount = occurrenceCount;
    }

    /// <summary>
    /// Gets the target page title of the wikilink.
    /// </summary>
    public string TargetTitle { get; }

    /// <summary>
    /// Gets the total number of occurrences of the wikilink.
    /// </summary>
    public int OccurrenceCount { get; }

    /// <summary>
    /// Gets the number of occurrences beyond the first wikilink.
    /// This does not imply that all subsequent occurrences
    /// should necessarily be removed.
    /// </summary>
    public int RedundantOccurrenceCount =>
        OccurrenceCount - 1;

    /// <summary>
    /// Gets the formatted display text for the duplicate wikilink.
    /// </summary>
    public string DisplayText =>
        $"{TargetTitle} ({OccurrenceCount})";

    /// <summary>
    /// Returns the formatted display text.
    /// </summary>
    public override string ToString() =>
        DisplayText;
}