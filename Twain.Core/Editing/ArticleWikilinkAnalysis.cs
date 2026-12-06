using System;
using System.Collections.Generic;
using System.Linq;

namespace Twain.Core.Editing;

/// <summary>
/// Represents the complete wikilink analysis of an article.
/// </summary>
/// <remarks>
/// Preserves the original article text and individual wikilink
/// analysis results, including occurrences that were excluded
/// from destination resolution.
///
/// Provides shared aggregate information for redirect processing,
/// editor highlighting, article alerts, diagnostics, article
/// statistics and future redlink analysis.
///
/// This model does not modify article content or perform API
/// requests.
/// </remarks>
public sealed class ArticleWikilinkAnalysis
{
    /// <summary>
    /// Initializes the complete wikilink analysis of an article.
    /// </summary>
    /// <param name="originalText">
    /// The original article text used during analysis.
    /// </param>
    /// <param name="results">
    /// The individual wikilink analysis results.
    /// </param>
    public ArticleWikilinkAnalysis(
        string originalText,
        IEnumerable<WikilinkAnalysisResult> results)
    {
        ArgumentNullException.ThrowIfNull(originalText);
        ArgumentNullException.ThrowIfNull(results);

        OriginalText = originalText;

        List<WikilinkAnalysisResult> analysisResults = new();

        foreach (WikilinkAnalysisResult result in results)
        {
            ArgumentNullException.ThrowIfNull(result);

            ValidateOccurrence(originalText, result);

            analysisResults.Add(result);
        }

        analysisResults.Sort(
            (left, right) =>
                left.Occurrence.StartIndex.CompareTo(
                    right.Occurrence.StartIndex));

        Results = analysisResults.AsReadOnly();
    }

    #region Original article

    /// <summary>
    /// Gets the original article text used during analysis.
    /// </summary>
    /// <remarks>
    /// All wikilink source positions refer to this exact
    /// article text snapshot.
    /// </remarks>
    public string OriginalText { get; }

    /// <summary>
    /// Determines whether the supplied article text matches
    /// the original text used during analysis.
    /// </summary>
    /// <param name="articleText">
    /// The current article text.
    /// </param>
    /// <returns>
    /// True when the analysis still corresponds to the
    /// supplied article text; otherwise, false.
    /// </returns>
    public bool MatchesArticleText(string articleText)
    {
        ArgumentNullException.ThrowIfNull(articleText);

        return string.Equals(
            OriginalText,
            articleText,
            StringComparison.Ordinal);
    }

    #endregion

    #region Analysis results

    /// <summary>
    /// Gets all individual wikilink analysis results,
    /// ordered by their original source positions.
    /// </summary>
    /// <remarks>
    /// Includes resolved, unconfirmed, excluded and
    /// unsupported occurrences.
    /// </remarks>
    public IReadOnlyList<WikilinkAnalysisResult> Results { get; }

    /// <summary>
    /// Gets the total number of extracted wikilink
    /// occurrences.
    /// </summary>
    public int TotalOccurrenceCount =>
        Results.Count;

    /// <summary>
    /// Gets whether the article contains any extracted
    /// wikilink occurrences.
    /// </summary>
    public bool HasWikilinks =>
        TotalOccurrenceCount > 0;

    /// <summary>
    /// Gets the number of occurrences with completed
    /// destination resolution.
    /// </summary>
    public int ResolvedOccurrenceCount =>
        Results.Count(result => result.IsResolved);

    /// <summary>
    /// Gets the number of occurrences whose destinations
    /// could not be reliably resolved.
    /// </summary>
    public int UnconfirmedOccurrenceCount =>
        Results.Count(result => result.IsUnconfirmed);

    /// <summary>
    /// Gets the number of occurrences deliberately
    /// excluded from destination resolution.
    /// </summary>
    public int ExcludedOccurrenceCount =>
        Results.Count(result => result.IsExcluded);

    /// <summary>
    /// Gets the number of occurrences containing
    /// unsupported wikilink syntax.
    /// </summary>
    public int UnsupportedOccurrenceCount =>
        Results.Count(result => result.IsUnsupported);

    /// <summary>
    /// Gets the number of occurrences eligible for which
    /// destination resolution was requested.
    /// </summary>
    /// <remarks>
    /// Includes resolved and unconfirmed occurrences.
    /// Does not represent the number of API requests.
    /// </remarks>
    public int AnalyzedOccurrenceCount =>
        ResolvedOccurrenceCount +
        UnconfirmedOccurrenceCount;

    /// <summary>
    /// Gets the number of distinct original titles
    /// associated with destination analysis.
    /// </summary>
    /// <remarks>
    /// Titles are compared using ordinal comparison.
    /// MediaWiki normalization may subsequently identify
    /// multiple original titles as the same page.
    /// </remarks>
    public int UniqueAnalyzedTargetCount =>
        Results
            .Where(result =>
                result.IsResolved ||
                result.IsUnconfirmed)
            .Select(result => result.Occurrence.TargetTitle)
            .Where(title => !string.IsNullOrWhiteSpace(title))
            .Distinct(StringComparer.Ordinal)
            .Count();

    /// <summary>
    /// Gets whether any analyzed occurrences remain
    /// unconfirmed.
    /// </summary>
    public bool HasUnconfirmedOccurrences =>
        UnconfirmedOccurrenceCount > 0;

    #endregion

    #region Redirect information

    /// <summary>
    /// Gets all occurrences with observed redirect mappings.
    /// </summary>
    public IEnumerable<WikilinkAnalysisResult> Redirects =>
        Results.Where(result => result.IsRedirect);

    /// <summary>
    /// Gets the total number of redirected wikilink
    /// occurrences.
    /// </summary>
    public int RedirectOccurrenceCount =>
        Results.Count(result => result.IsRedirect);

    /// <summary>
    /// Gets the number of distinct original titles
    /// identified as redirects.
    /// </summary>
    public int UniqueRedirectSourceCount =>
        Redirects
            .Select(result => result.Occurrence.TargetTitle)
            .Distinct(StringComparer.Ordinal)
            .Count();

    /// <summary>
    /// Gets whether the article contains any observed
    /// redirected wikilink occurrences.
    /// </summary>
    public bool HasRedirects =>
        Results.Any(result => result.IsRedirect);

    /// <summary>
    /// Gets all occurrences with multiple observed
    /// redirect steps.
    /// </summary>
    public IEnumerable<WikilinkAnalysisResult>
        MultipleLevelRedirects =>
            Results.Where(
                result => result.IsMultipleLevelRedirect);

    /// <summary>
    /// Gets the number of multiple-level redirect
    /// occurrences.
    /// </summary>
    public int MultipleLevelRedirectOccurrenceCount =>
        Results.Count(
            result => result.IsMultipleLevelRedirect);

    /// <summary>
    /// Gets all redirect occurrences with confirmed
    /// missing destinations.
    /// </summary>
    public IEnumerable<WikilinkAnalysisResult>
        BrokenRedirects =>
            Results.Where(
                result => result.IsBrokenRedirect);

    /// <summary>
    /// Gets the number of broken redirect occurrences.
    /// </summary>
    public int BrokenRedirectOccurrenceCount =>
        Results.Count(
            result => result.IsBrokenRedirect);

    /// <summary>
    /// Gets all occurrences with observed circular
    /// redirect chains.
    /// </summary>
    public IEnumerable<WikilinkAnalysisResult>
        CircularRedirects =>
            Results.Where(
                result => result.IsCircularRedirect);

    /// <summary>
    /// Gets the number of circular redirect occurrences.
    /// </summary>
    public int CircularRedirectOccurrenceCount =>
        Results.Count(
            result => result.IsCircularRedirect);

    /// <summary>
    /// Gets all redirects targeting specific page sections.
    /// </summary>
    public IEnumerable<WikilinkAnalysisResult>
        SectionRedirects =>
            Results.Where(
                result => result.IsSectionRedirect);

    /// <summary>
    /// Gets the number of section redirect occurrences.
    /// </summary>
    public int SectionRedirectOccurrenceCount =>
        Results.Count(
            result => result.IsSectionRedirect);

    /// <summary>
    /// Gets all redirects identified as crossing namespace
    /// boundaries based on available namespace information.
    /// </summary>
    public IEnumerable<WikilinkAnalysisResult>
        CrossNamespaceRedirects =>
            Results.Where(
                result => result.IsCrossNamespaceRedirect);

    /// <summary>
    /// Gets the number of cross-namespace redirect
    /// occurrences.
    /// </summary>
    public int CrossNamespaceRedirectOccurrenceCount =>
        Results.Count(
            result => result.IsCrossNamespaceRedirect);

    /// <summary>
    /// Gets all redirect occurrences with conflicting
    /// destination section fragments.
    /// </summary>
    public IEnumerable<WikilinkAnalysisResult>
        AmbiguousFragmentRedirects =>
            Results.Where(
                result =>
                    result.IsRedirect &&
                    result.HasAmbiguousFragment);

    /// <summary>
    /// Gets the number of redirect occurrences with
    /// ambiguous destination section fragments.
    /// </summary>
    public int AmbiguousFragmentRedirectOccurrenceCount =>
        AmbiguousFragmentRedirects.Count();

    /// <summary>
    /// Gets all redirect occurrences with incomplete
    /// destination resolution.
    /// </summary>
    public IEnumerable<WikilinkAnalysisResult>
        IncompleteRedirects =>
            Results.Where(
                result =>
                    result.IsRedirect &&
                    result.IsIncomplete);

    /// <summary>
    /// Gets the number of incompletely resolved
    /// redirect occurrences.
    /// </summary>
    public int IncompleteRedirectOccurrenceCount =>
        IncompleteRedirects.Count();

    #endregion

    #region Missing destination information

    /// <summary>
    /// Gets all occurrences referencing confirmed
    /// missing non-redirect pages.
    /// </summary>
    public IEnumerable<WikilinkAnalysisResult>
        MissingPages =>
            Results.Where(
                result => result.IsMissingPage);

    /// <summary>
    /// Gets the number of occurrences referencing
    /// confirmed missing non-redirect pages.
    /// </summary>
    public int MissingPageOccurrenceCount =>
        Results.Count(
            result => result.IsMissingPage);

    /// <summary>
    /// Gets all occurrences classified as ordinary redlinks.
    /// </summary>
    public IEnumerable<WikilinkAnalysisResult> Redlinks =>
        Results.Where(result => result.IsRedlink);

    /// <summary>
    /// Gets the total number of redlink occurrences.
    /// </summary>
    public int RedlinkOccurrenceCount =>
        Results.Count(result => result.IsRedlink);

    /// <summary>
    /// Gets the number of distinct original titles
    /// classified as redlinks.
    /// </summary>
    public int UniqueRedlinkTargetCount =>
        Redlinks
            .Select(result => result.Occurrence.TargetTitle)
            .Distinct(StringComparer.Ordinal)
            .Count();

    /// <summary>
    /// Gets whether the article contains any occurrences
    /// classified as ordinary redlinks.
    /// </summary>
    public bool HasRedlinks =>
        Results.Any(result => result.IsRedlink);

    #endregion

    #region Additional destination information

    /// <summary>
    /// Gets all occurrences with invalid destination titles.
    /// </summary>
    public IEnumerable<WikilinkAnalysisResult>
        InvalidDestinations =>
            Results.Where(
                result => result.IsInvalidDestination);

    /// <summary>
    /// Gets the number of occurrences with invalid
    /// destination titles.
    /// </summary>
    public int InvalidDestinationOccurrenceCount =>
        Results.Count(
            result => result.IsInvalidDestination);

    /// <summary>
    /// Gets all confirmed interwiki occurrences and
    /// occurrences resolving to interwiki destinations.
    /// </summary>
    public IEnumerable<WikilinkAnalysisResult>
        InterwikiLinks =>
            Results.Where(result => result.IsInterwiki);

    /// <summary>
    /// Gets the number of interwiki occurrences.
    /// </summary>
    public int InterwikiOccurrenceCount =>
        Results.Count(result => result.IsInterwiki);

    /// <summary>
    /// Gets all occurrences whose preliminary namespace
    /// classification conflicts with API information.
    /// </summary>
    public IEnumerable<WikilinkAnalysisResult>
        NamespaceConflicts =>
            Results.Where(
                result => result.HasNamespaceConflict);

    /// <summary>
    /// Gets the number of occurrences with conflicting
    /// namespace information.
    /// </summary>
    public int NamespaceConflictOccurrenceCount =>
        Results.Count(
            result => result.HasNamespaceConflict);

    #endregion

    #region Source validation

    /// <summary>
    /// Validates that an analyzed wikilink occurrence
    /// corresponds to the original article text.
    /// </summary>
    /// <remarks>
    /// Both the complete wikilink range and the original
    /// target range are validated.
    ///
    /// Nested and overlapping occurrence ranges are
    /// permitted because they may represent legitimate
    /// nested wikilinks.
    /// </remarks>
    private static void ValidateOccurrence(
        string originalText,
        WikilinkAnalysisResult result)
    {
        var occurrence = result.Occurrence;

        if (!MatchesSourceRange(
                originalText,
                occurrence.StartIndex,
                occurrence.OriginalText))
        {
            throw new ArgumentException(
                "A wikilink occurrence does not match " +
                "the original article text.",
                nameof(result));
        }

        if (!MatchesSourceRange(
                originalText,
                occurrence.TargetStartIndex,
                occurrence.OriginalTarget))
        {
            throw new ArgumentException(
                "A wikilink target does not match " +
                "the original article text.",
                nameof(result));
        }

        if (occurrence.Length < 4 ||
            !occurrence.OriginalText.StartsWith(
                "[[", StringComparison.Ordinal) ||
            !occurrence.OriginalText.EndsWith(
                "]]", StringComparison.Ordinal) ||
            occurrence.TargetStartIndex !=
                occurrence.StartIndex + 2 ||
            occurrence.TargetEndIndex >
                occurrence.EndIndex - 2)
        {
            throw new ArgumentException(
                "A wikilink occurrence contains an invalid " +
                "target range.",
                nameof(result));
        }
    }

    /// <summary>
    /// Determines whether the supplied source text matches
    /// the original article at the specified position.
    /// </summary>
    private static bool MatchesSourceRange(
        string originalText,
        int startIndex,
        string expectedText)
    {
        if (startIndex < 0 ||
            startIndex > originalText.Length ||
            expectedText.Length >
                originalText.Length - startIndex)
        {
            return false;
        }

        return originalText
            .AsSpan(startIndex, expectedText.Length)
            .SequenceEqual(expectedText.AsSpan());
    }

    #endregion
}