using System.Threading;
using Twain.Core.Parse.Wikilinks;

namespace Twain.Core.Parse;

/// <summary>
/// Analyzes structured wikilink occurrences to identify
/// targets referenced more than once within an article.
/// </summary>
/// <remarks>
/// Preserves the original wikilink occurrences and their
/// character positions.
///
/// This analyzer does not modify article text, resolve
/// redirects, perform API requests or determine whether
/// individual occurrences should be removed.
/// </remarks>
public sealed class DuplicateWikilinkAnalyzer
{
    private readonly WikilinkExtractor _extractor;

    /// <summary>
    /// Initializes a duplicate wikilink analyzer.
    /// </summary>
    /// <param name="extractor">
    /// The extractor used to identify structured
    /// wikilink occurrences.
    /// </param>
    public DuplicateWikilinkAnalyzer(
        WikilinkExtractor extractor)
    {
        ArgumentNullException.ThrowIfNull(extractor);

        _extractor = extractor;
    }

    /// <summary>
    /// Extracts and analyzes duplicate wikilinks
    /// within the supplied article text.
    /// </summary>
    /// <param name="articleText">
    /// The original article wikitext.
    /// </param>
    /// <param name="cancellationToken">
    /// Token used to cancel extraction and analysis.
    /// </param>
    /// <returns>
    /// A read-only collection of duplicate wikilink results.
    /// </returns>
    public IReadOnlyList<DuplicateWikilinkResult> Analyze(
        string articleText,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(articleText);

        cancellationToken.ThrowIfCancellationRequested();

        IReadOnlyList<WikilinkOccurrence> occurrences =
            _extractor.Extract(
                articleText,
                cancellationToken);

        return AnalyzeOccurrences(
            occurrences,
            cancellationToken);
    }

    /// <summary>
    /// Analyzes previously extracted wikilink occurrences
    /// without extracting the article text again.
    /// </summary>
    /// <param name="occurrences">
    /// The structured wikilink occurrences from an article.
    /// </param>
    /// <param name="cancellationToken">
    /// Token used to cancel analysis.
    /// </param>
    /// <returns>
    /// A read-only collection of duplicate wikilink results.
    /// </returns>
    public IReadOnlyList<DuplicateWikilinkResult>
        AnalyzeOccurrences(
            IEnumerable<WikilinkOccurrence> occurrences,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(occurrences);

        cancellationToken.ThrowIfCancellationRequested();

        Dictionary<string, List<WikilinkOccurrence>> groups =
            new(StringComparer.Ordinal);

        foreach (WikilinkOccurrence occurrence in occurrences)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (occurrence is null)
            {
                throw new ArgumentException(
                    "Occurrences cannot contain null entries.",
                    nameof(occurrences));
            }

            string target = GetGroupingTarget(occurrence);

            if (string.IsNullOrWhiteSpace(target))
                continue;

            if (WikiRegexes.Dates.IsMatch(target) ||
                WikiRegexes.Dates2.IsMatch(target))
            {
                continue;
            }

            if (!groups.TryGetValue(
                    target,
                    out List<WikilinkOccurrence>? group))
            {
                group = new List<WikilinkOccurrence>();

                groups.Add(target, group);
            }

            group.Add(occurrence);
        }

        List<DuplicateWikilinkResult> results = new();

        foreach (KeyValuePair<
                     string,
                     List<WikilinkOccurrence>> group in groups)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (group.Value.Count < 2)
                continue;

            results.Add(
                new DuplicateWikilinkResult(
                    group.Key,
                    group.Value));
        }

        results.Sort(
            (left, right) =>
                StringComparer.CurrentCulture.Compare(
                    left.TargetTitle,
                    right.TargetTitle));

        cancellationToken.ThrowIfCancellationRequested();

        return results.AsReadOnly();
    }

    /// <summary>
    /// Determines the target used to group duplicate
    /// wikilink occurrences.
    /// </summary>
    /// <remarks>
    /// Preserves leading colons and section fragments.
    /// Applies the existing project-specific first-letter
    /// capitalization rules.
    ///
    /// This is a duplicate grouping key rather than a
    /// MediaWiki API-normalized destination title.
    /// </remarks>
    private static string GetGroupingTarget(
        WikilinkOccurrence occurrence)
    {
        return Tools.TurnFirstToUpper(
            occurrence.OriginalTarget.Trim(' '));
    }
}