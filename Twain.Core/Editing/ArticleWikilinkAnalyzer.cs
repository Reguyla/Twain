using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Twain.Core.API;
using Twain.Core.Parse;

namespace Twain.Core.Editing;

/// <summary>
/// Performs read-only analysis of wikilink occurrences
/// and their destinations within an article.
/// </summary>
/// <remarks>
/// Coordinates wikilink extraction, destination resolution
/// and article-level analysis.
///
/// Identical original target titles are resolved only once
/// during each analysis operation. Individual occurrences
/// retain their original markup, display text, section
/// fragments and source positions.
///
/// This component does not modify article content, apply
/// redirect bypassing, generate edit summaries or interact
/// with the user interface.
/// </remarks>
public sealed class ArticleWikilinkAnalyzer
{
    private readonly WikilinkExtractor Extractor;

    private readonly RedirectResolver Resolver;

    /// <summary>
    /// Initializes an article wikilink analyzer using the
    /// supplied extraction and resolution components.
    /// </summary>
    /// <param name="extractor">
    /// The wikilink extractor configured with the available
    /// wiki-specific classification information.
    /// </param>
    /// <param name="resolver">
    /// The destination resolver associated with the
    /// current wiki session.
    /// </param>
    /// <remarks>
    /// Both components must correspond to the same wiki
    /// when performing live article analysis.
    /// </remarks>
    public ArticleWikilinkAnalyzer(
        WikilinkExtractor extractor,
        RedirectResolver resolver)
    {
        ArgumentNullException.ThrowIfNull(extractor);
        ArgumentNullException.ThrowIfNull(resolver);

        Extractor = extractor;
        Resolver = resolver;
    }

    #region Article analysis

    /// <summary>
    /// Analyzes the wikilink occurrences contained within
    /// the supplied article text.
    /// </summary>
    /// <param name="articleText">
    /// The original article wikitext.
    /// </param>
    /// <param name="cancellationToken">
    /// Token used to cancel extraction, destination
    /// resolution and result construction.
    /// </param>
    /// <returns>
    /// The complete article wikilink analysis, including
    /// resolved, unconfirmed, excluded and unsupported
    /// occurrences.
    /// </returns>
    /// <remarks>
    /// All source positions refer to the original article
    /// text supplied to this operation.
    ///
    /// API errors and cancellation are propagated to the
    /// caller rather than converted into missing-page
    /// or successful analysis results.
    /// </remarks>
    public async Task<ArticleWikilinkAnalysis> AnalyzeAsync(
        string articleText,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(articleText);

        cancellationToken.ThrowIfCancellationRequested();

        IReadOnlyList<WikilinkOccurrence> occurrences =
            Extractor.Extract(
                articleText,
                cancellationToken);

        if (occurrences.Count == 0)
        {
            return new ArticleWikilinkAnalysis(
                articleText,
                Array.Empty<WikilinkAnalysisResult>());
        }

        IReadOnlyList<string> targets =
            CollectResolutionTargets(
                occurrences,
                cancellationToken);

        IReadOnlyDictionary<string, RedirectResolution>
            resolutions;

        if (targets.Count > 0)
        {
            resolutions = await Resolver.ResolveAsync(
                targets,
                cancellationToken).ConfigureAwait(false);
        }
        else
        {
            resolutions =
                new Dictionary<string, RedirectResolution>(
                    StringComparer.Ordinal);
        }

        cancellationToken.ThrowIfCancellationRequested();

        IReadOnlyList<WikilinkAnalysisResult> results =
            CreateAnalysisResults(
                occurrences,
                resolutions,
                cancellationToken);

        ArticleWikilinkAnalysis analysis = new(
            articleText,
            results);

        cancellationToken.ThrowIfCancellationRequested();

        return analysis;
    }

    #endregion

    #region Target collection

    /// <summary>
    /// Collects distinct original page titles eligible
    /// for destination resolution.
    /// </summary>
    /// <param name="occurrences">
    /// The extracted wikilink occurrences.
    /// </param>
    /// <param name="cancellationToken">
    /// Token used to cancel target collection.
    /// </param>
    /// <returns>
    /// Distinct original target titles in their first
    /// observed source order.
    /// </returns>
    /// <remarks>
    /// Titles are compared using ordinal comparison.
    /// Normalization and language-specific title conversion
    /// remain the responsibility of the MediaWiki API.
    ///
    /// Section fragments are not submitted because they
    /// are preserved separately by the wikilink extractor.
    /// </remarks>
    private static IReadOnlyList<string>
        CollectResolutionTargets(
            IReadOnlyList<WikilinkOccurrence> occurrences,
            CancellationToken cancellationToken)
    {
        List<string> targets = new();

        HashSet<string> uniqueTargets =
            new(StringComparer.Ordinal);

        foreach (WikilinkOccurrence occurrence in occurrences)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!ShouldResolveOccurrence(occurrence))
                continue;

            if (uniqueTargets.Add(occurrence.TargetTitle))
            {
                targets.Add(occurrence.TargetTitle);
            }
        }

        return targets.AsReadOnly();
    }

    /// <summary>
    /// Determines whether an individual wikilink occurrence
    /// is eligible for destination resolution.
    /// </summary>
    /// <remarks>
    /// Eligibility for destination analysis does not imply
    /// eligibility for automatic redirect bypassing.
    ///
    /// Category assignments and file embeddings may be
    /// analyzed without modifying their original markup.
    ///
    /// Unknown prefixes may be submitted for API validation,
    /// but their preliminary classification is preserved.
    ///
    /// Local section references, relative references,
    /// confirmed interwiki links, special namespace links
    /// and unsupported syntax are excluded.
    /// </remarks>
    private static bool ShouldResolveOccurrence(
        WikilinkOccurrence occurrence)
    {
        if (string.IsNullOrWhiteSpace(
                occurrence.TargetTitle))
        {
            return false;
        }

        if (occurrence.IsSpecialPage ||
            occurrence.IsMediaLink)
        {
            return false;
        }

        return occurrence.LinkKind switch
        {
            WikilinkKind.Local => true,

            WikilinkKind.Unknown => true,

            _ => false
        };
    }

    #endregion

    #region Result construction

    /// <summary>
    /// Associates destination resolution information
    /// with every original wikilink occurrence.
    /// </summary>
    /// <remarks>
    /// Occurrences referencing identical original titles
    /// share the same resolution result while retaining
    /// their individual source information.
    ///
    /// Occurrences excluded from resolution remain present
    /// in the resulting article analysis.
    /// </remarks>
    private static IReadOnlyList<WikilinkAnalysisResult>
        CreateAnalysisResults(
            IReadOnlyList<WikilinkOccurrence> occurrences,
            IReadOnlyDictionary<string, RedirectResolution>
                resolutions,
            CancellationToken cancellationToken)
    {
        List<WikilinkAnalysisResult> results =
            new(occurrences.Count);

        foreach (WikilinkOccurrence occurrence in occurrences)
        {
            cancellationToken.ThrowIfCancellationRequested();

            WikilinkAnalysisResult result =
                CreateAnalysisResult(
                    occurrence,
                    resolutions);

            results.Add(result);
        }

        return results.AsReadOnly();
    }

    /// <summary>
    /// Creates the analysis result for an individual
    /// wikilink occurrence.
    /// </summary>
    /// <remarks>
    /// Missing resolution information is treated as
    /// unconfirmed rather than as a missing destination.
    ///
    /// Incomplete or circular redirect resolutions retain
    /// their observed redirect information even when the
    /// final destination cannot be reliably resolved.
    /// </remarks>
    private static WikilinkAnalysisResult CreateAnalysisResult(
        WikilinkOccurrence occurrence,
        IReadOnlyDictionary<string, RedirectResolution>
            resolutions)
    {
        if (occurrence.LinkKind == WikilinkKind.Unsupported)
        {
            return new WikilinkAnalysisResult(
                occurrence,
                WikilinkAnalysisStatus.Unsupported);
        }

        if (!ShouldResolveOccurrence(occurrence))
        {
            return new WikilinkAnalysisResult(
                occurrence,
                WikilinkAnalysisStatus.Excluded);
        }

        if (!resolutions.TryGetValue(
                occurrence.TargetTitle,
                out RedirectResolution? resolution) ||
            resolution == null)
        {
            return new WikilinkAnalysisResult(
                occurrence,
                WikilinkAnalysisStatus.Unconfirmed);
        }

        WikilinkAnalysisStatus analysisStatus =
            resolution.IsResolved
                ? WikilinkAnalysisStatus.Resolved
                : WikilinkAnalysisStatus.Unconfirmed;

        return new WikilinkAnalysisResult(
            occurrence,
            analysisStatus,
            resolution);
    }

    #endregion
}