using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Twain.Core.Editing;

/// <summary>
/// Represents the complete result of bypassing redirected
/// wikilinks within article content.
/// </summary>
/// <remarks>
/// Preserves the original article text, modified article text,
/// successful modifications and skipped redirect occurrences.
///
/// Provides aggregate statistics for edit summaries, diagnostics,
/// processing reports and future user-interface features.
///
/// All recorded source positions refer to the original article
/// text before redirect bypass processing was performed.
///
/// This model does not perform API requests or determine whether
/// individual redirects are eligible for bypassing.
/// </remarks>
public sealed class RedirectBypassResult
{
    /// <summary>
    /// Initializes the result of a redirect bypass operation.
    /// </summary>
    /// <param name="originalText">
    /// The article text before redirect bypass processing.
    /// </param>
    /// <param name="modifiedText">
    /// The article text after redirect bypass processing.
    /// </param>
    /// <param name="changes">
    /// The successful redirect bypass modifications.
    /// </param>
    /// <param name="skipped">
    /// The observed redirects excluded from processing.
    /// </param>
    /// <remarks>
    /// The supplied collections are copied and ordered by
    /// their original article positions.
    ///
    /// The modified article text must be reproducible from
    /// the original article text and recorded changes.
    /// </remarks>
    public RedirectBypassResult(
        string originalText,
        string modifiedText,
        IEnumerable<RedirectBypassChange> changes,
        IEnumerable<RedirectBypassSkip> skipped)
    {
        ArgumentNullException.ThrowIfNull(originalText);
        ArgumentNullException.ThrowIfNull(modifiedText);
        ArgumentNullException.ThrowIfNull(changes);
        ArgumentNullException.ThrowIfNull(skipped);

        List<RedirectBypassChange> orderedChanges = new();

        foreach (RedirectBypassChange change in changes)
        {
            ArgumentNullException.ThrowIfNull(change);
            orderedChanges.Add(change);
        }

        List<RedirectBypassSkip> orderedSkipped = new();

        foreach (RedirectBypassSkip skip in skipped)
        {
            ArgumentNullException.ThrowIfNull(skip);
            orderedSkipped.Add(skip);
        }

        orderedChanges.Sort(
            (left, right) =>
                left.StartIndex.CompareTo(right.StartIndex));

        orderedSkipped.Sort(
            (left, right) =>
                left.StartIndex.CompareTo(right.StartIndex));

        ValidateChanges(
            originalText,
            orderedChanges);

        ValidateSkippedOccurrences(
            originalText,
            orderedChanges,
            orderedSkipped);

        ValidateModifiedText(
            originalText,
            modifiedText,
            orderedChanges);

        OriginalText = originalText;
        ModifiedText = modifiedText;

        Changes = orderedChanges.AsReadOnly();
        Skipped = orderedSkipped.AsReadOnly();
    }

    #region Article content

    /// <summary>
    /// Gets the original article text before redirect
    /// bypass processing.
    /// </summary>
    public string OriginalText { get; }

    /// <summary>
    /// Gets the article text after redirect bypass processing.
    /// </summary>
    public string ModifiedText { get; }

    /// <summary>
    /// Gets whether redirect bypass processing modified
    /// the article text.
    /// </summary>
    public bool HasChanges =>
        Changes.Count > 0;

    /// <summary>
    /// Gets the length of the original article text.
    /// </summary>
    public int OriginalLength =>
        OriginalText.Length;

    /// <summary>
    /// Gets the length of the modified article text.
    /// </summary>
    public int ModifiedLength =>
        ModifiedText.Length;

    /// <summary>
    /// Gets the total difference in article text length
    /// resulting from redirect bypass processing.
    /// </summary>
    /// <remarks>
    /// A positive value indicates an increase in length.
    /// A negative value indicates a decrease in length.
    /// </remarks>
    public int LengthDifference =>
        ModifiedLength - OriginalLength;

    #endregion

    #region Processing results

    /// <summary>
    /// Gets the successful redirect bypass modifications,
    /// ordered by their original article positions.
    /// </summary>
    public IReadOnlyList<RedirectBypassChange> Changes { get; }

    /// <summary>
    /// Gets the skipped redirect occurrences,
    /// ordered by their original article positions.
    /// </summary>
    public IReadOnlyList<RedirectBypassSkip> Skipped { get; }

    /// <summary>
    /// Gets whether any redirect occurrences were skipped.
    /// </summary>
    public bool HasSkippedRedirects =>
        Skipped.Count > 0;

    /// <summary>
    /// Gets whether any observed redirect occurrences
    /// were included in this processing result.
    /// </summary>
    public bool HasRedirects =>
        TotalRedirectOccurrenceCount > 0;

    #endregion

    #region Occurrence statistics

    /// <summary>
    /// Gets the number of individual wikilink occurrences
    /// successfully modified.
    /// </summary>
    public int ChangedOccurrenceCount =>
        Changes.Count;

    /// <summary>
    /// Gets the number of individual redirect occurrences
    /// excluded from bypass processing.
    /// </summary>
    public int SkippedOccurrenceCount =>
        Skipped.Count;

    /// <summary>
    /// Gets the total number of observed redirect occurrences
    /// represented by this processing result.
    /// </summary>
    public int TotalRedirectOccurrenceCount =>
        ChangedOccurrenceCount + SkippedOccurrenceCount;

    /// <summary>
    /// Gets the number of successfully modified occurrences
    /// involving multiple-level redirects.
    /// </summary>
    public int MultipleLevelRedirectChangeCount =>
        Changes.Count(
            change => change.IsMultipleLevelRedirect);

    /// <summary>
    /// Gets the number of successfully modified occurrences
    /// whose redirects targeted specific destination sections.
    /// </summary>
    public int SectionRedirectChangeCount =>
        Changes.Count(
            change => change.IsSectionRedirect);

    /// <summary>
    /// Gets the number of successful modifications whose
    /// replacement targets contain section fragments.
    /// </summary>
    /// <remarks>
    /// Includes fragments preserved from original wikilinks
    /// as well as fragments supplied by redirect resolution.
    /// </remarks>
    public int SectionTargetChangeCount =>
        Changes.Count(
            change => change.HasReplacementSectionFragment);

    #endregion

    #region Unique target statistics

    /// <summary>
    /// Gets the number of distinct original redirect source
    /// titles successfully bypassed.
    /// </summary>
    /// <remarks>
    /// Titles are compared using ordinal comparison.
    /// Differently written original source titles remain
    /// distinct even when they normalize to the same page.
    /// </remarks>
    public int UniqueChangedSourceCount =>
        Changes
            .Select(change => change.SourceTitle)
            .Distinct(StringComparer.Ordinal)
            .Count();

    /// <summary>
    /// Gets the number of distinct original redirect source
    /// titles excluded from bypass processing.
    /// </summary>
    public int UniqueSkippedSourceCount =>
        Skipped
            .Select(skip => skip.SourceTitle)
            .Distinct(StringComparer.Ordinal)
            .Count();

    /// <summary>
    /// Gets the total number of distinct original redirect
    /// source titles represented by this processing result.
    /// </summary>
    /// <remarks>
    /// A source title appearing in both the successful
    /// and skipped collections is counted only once.
    /// </remarks>
    public int UniqueRedirectSourceCount =>
        Changes
            .Select(change => change.SourceTitle)
            .Concat(
                Skipped.Select(skip => skip.SourceTitle))
            .Distinct(StringComparer.Ordinal)
            .Count();

    /// <summary>
    /// Gets the number of distinct resolved destination
    /// page titles used by successful modifications.
    /// </summary>
    /// <remarks>
    /// Different section fragments within the same
    /// destination page are counted as one destination.
    /// </remarks>
    public int UniqueDestinationCount =>
        Changes
            .Select(change => change.DestinationTitle)
            .Distinct(StringComparer.Ordinal)
            .Count();

    /// <summary>
    /// Gets the number of distinct replacement targets
    /// used by successful modifications.
    /// </summary>
    /// <remarks>
    /// Unlike destination page counts, this count
    /// distinguishes section fragments and leading colons.
    /// </remarks>
    public int UniqueReplacementTargetCount =>
        Changes
            .Select(change => change.ReplacementTarget)
            .Distinct(StringComparer.Ordinal)
            .Count();

    #endregion

    #region Skip statistics

    /// <summary>
    /// Gets the skipped occurrences associated with
    /// the specified primary skip reason.
    /// </summary>
    /// <param name="reason">
    /// The skip reason to retrieve.
    /// </param>
    /// <returns>
    /// The matching skipped occurrences in their
    /// original article order.
    /// </returns>
    public IEnumerable<RedirectBypassSkip> GetSkippedByReason(
        RedirectBypassSkipReason reason)
    {
        if (!Enum.IsDefined(reason))
        {
            throw new ArgumentOutOfRangeException(
                nameof(reason));
        }

        return Skipped.Where(
            skip => skip.Reason == reason);
    }

    /// <summary>
    /// Gets the number of skipped occurrences associated
    /// with the specified primary skip reason.
    /// </summary>
    public int GetSkippedCount(
        RedirectBypassSkipReason reason)
    {
        return GetSkippedByReason(reason).Count();
    }

    #endregion

    #region Result validation

    /// <summary>
    /// Validates successful modifications against the
    /// original article text.
    /// </summary>
    /// <remarks>
    /// Successful modifications must reference valid,
    /// non-overlapping source ranges.
    /// </remarks>
    private static void ValidateChanges(
        string originalText,
        IReadOnlyList<RedirectBypassChange> changes)
    {
        int previousEndIndex = 0;

        foreach (RedirectBypassChange change in changes)
        {
            if (!MatchesSourceRange(
                    originalText,
                    change.StartIndex,
                    change.OriginalText))
            {
                throw new ArgumentException(
                    "A redirect bypass change does not " +
                    "match the original article text.",
                    nameof(changes));
            }

            if (change.StartIndex < previousEndIndex)
            {
                throw new ArgumentException(
                    "Redirect bypass changes must not " +
                    "contain overlapping source ranges.",
                    nameof(changes));
            }

            previousEndIndex = change.EndIndex;
        }
    }

    /// <summary>
    /// Validates skipped occurrences against the
    /// original article text and successful modifications.
    /// </summary>
    /// <remarks>
    /// Skipped occurrences may overlap other occurrences,
    /// as nested wikilinks can occupy overlapping ranges.
    ///
    /// An identical source occurrence must not be recorded
    /// more than once or appear in both result collections.
    /// </remarks>
    private static void ValidateSkippedOccurrences(
        string originalText,
        IReadOnlyList<RedirectBypassChange> changes,
        IReadOnlyList<RedirectBypassSkip> skipped)
    {
        var changedRanges =
            new HashSet<(int StartIndex, int Length)>();

        foreach (RedirectBypassChange change in changes)
        {
            changedRanges.Add(
                (change.StartIndex, change.OriginalLength));
        }

        var skippedRanges =
            new HashSet<(int StartIndex, int Length)>();

        foreach (RedirectBypassSkip skip in skipped)
        {
            if (!MatchesSourceRange(
                    originalText,
                    skip.StartIndex,
                    skip.OriginalText))
            {
                throw new ArgumentException(
                    "A skipped redirect does not match " +
                    "the original article text.",
                    nameof(skipped));
            }

            var range =
                (skip.StartIndex, skip.OriginalLength);

            if (changedRanges.Contains(range))
            {
                throw new ArgumentException(
                    "A redirect occurrence cannot be " +
                    "both modified and skipped.",
                    nameof(skipped));
            }

            if (!skippedRanges.Add(range))
            {
                throw new ArgumentException(
                    "A skipped redirect occurrence " +
                    "must not be recorded more than once.",
                    nameof(skipped));
            }
        }
    }

    /// <summary>
    /// Determines whether the supplied text matches
    /// the specified original article source range.
    /// </summary>
    private static bool MatchesSourceRange(
        string originalText,
        int startIndex,
        string expectedText)
    {
        if (startIndex < 0 ||
            startIndex > originalText.Length ||
            expectedText.Length < 4 ||
            expectedText.Length >
                originalText.Length - startIndex)
        {
            return false;
        }

        if (!expectedText.StartsWith(
                "[[", StringComparison.Ordinal) ||
            !expectedText.EndsWith(
                "]]", StringComparison.Ordinal))
        {
            return false;
        }

        return originalText
            .AsSpan(startIndex, expectedText.Length)
            .SequenceEqual(expectedText.AsSpan());
    }

    /// <summary>
    /// Verifies that the modified article text is
    /// consistent with the recorded successful changes.
    /// </summary>
    /// <remarks>
    /// Reconstructs the expected article text using the
    /// original source positions and replacement markup.
    ///
    /// Unmodified content between successful replacements
    /// must remain unchanged.
    /// </remarks>
    private static void ValidateModifiedText(
        string originalText,
        string modifiedText,
        IReadOnlyList<RedirectBypassChange> changes)
    {
        if (changes.Count == 0)
        {
            if (!string.Equals(
                    originalText,
                    modifiedText,
                    StringComparison.Ordinal))
            {
                throw new ArgumentException(
                    "The article text was modified without " +
                    "any recorded redirect bypass changes.",
                    nameof(modifiedText));
            }

            return;
        }

        StringBuilder expectedText = new(
            modifiedText.Length);

        int currentPosition = 0;

        foreach (RedirectBypassChange change in changes)
        {
            int unchangedLength =
                change.StartIndex - currentPosition;

            expectedText.Append(
                originalText,
                currentPosition,
                unchangedLength);

            expectedText.Append(
                change.ReplacementText);

            currentPosition = change.EndIndex;
        }

        expectedText.Append(
            originalText,
            currentPosition,
            originalText.Length - currentPosition);

        if (!string.Equals(
                expectedText.ToString(),
                modifiedText,
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "The modified article text is inconsistent " +
                "with the recorded redirect bypass changes.",
                nameof(modifiedText));
        }
    }

    #endregion
}