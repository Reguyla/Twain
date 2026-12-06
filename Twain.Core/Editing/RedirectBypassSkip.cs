using System;
using Twain.Core.API;
using Twain.Core.Parse;

namespace Twain.Core.Editing;

/// <summary>
/// Identifies the reason an observed redirect was not
/// bypassed within article content.
/// </summary>
/// <remarks>
/// These values describe processing decisions rather than
/// article alerts. A skipped redirect does not necessarily
/// indicate a problem with the article or its destination.
/// </remarks>
public enum RedirectBypassSkipReason
{
    /// <summary>
    /// The redirect resolution could not be confirmed.
    /// </summary>
    UnconfirmedResolution,

    /// <summary>
    /// The available redirect resolution is incomplete.
    /// </summary>
    IncompleteResolution,

    /// <summary>
    /// The redirect destination page does not exist.
    /// </summary>
    BrokenRedirect,

    /// <summary>
    /// A circular redirect chain was detected.
    /// </summary>
    CircularRedirect,

    /// <summary>
    /// The redirect destination title is invalid.
    /// </summary>
    InvalidDestination,

    /// <summary>
    /// The redirect destination belongs to another wiki.
    /// </summary>
    InterwikiDestination,

    /// <summary>
    /// Conflicting section fragments were observed
    /// within the redirect chain.
    /// </summary>
    AmbiguousFragment,

    /// <summary>
    /// Both the original wikilink and the redirect
    /// destination specify section fragments whose
    /// combined behavior cannot safely be preserved.
    /// </summary>
    ConflictingSectionFragments,

    /// <summary>
    /// The source or destination namespace could not
    /// be established.
    /// </summary>
    UnknownNamespace,

    /// <summary>
    /// Namespace information obtained from different
    /// analysis sources is inconsistent.
    /// </summary>
    NamespaceConflict,

    /// <summary>
    /// The redirect crosses namespace boundaries.
    /// </summary>
    CrossNamespaceRedirect,

    /// <summary>
    /// The wikilink classification is not supported
    /// for automatic redirect bypassing.
    /// </summary>
    UnsupportedLinkKind,

    /// <summary>
    /// The wikilink represents category membership
    /// rather than an ordinary navigational link.
    /// </summary>
    CategoryMembership,

    /// <summary>
    /// The wikilink represents embedded media rather
    /// than an ordinary navigational link.
    /// </summary>
    FileEmbedding,

    /// <summary>
    /// The wikilink references a special page.
    /// </summary>
    SpecialPage,

    /// <summary>
    /// The wikilink references media directly.
    /// </summary>
    MediaLink,

    /// <summary>
    /// The wikilink contains an empty pipe whose
    /// displayed text cannot safely be preserved.
    /// </summary>
    EmptyPipe,

    /// <summary>
    /// The wikilink is nested within another wikilink.
    /// </summary>
    NestedWikilink,

    /// <summary>
    /// The wikilink contains one or more nested wikilinks.
    /// </summary>
    ContainsNestedWikilinks,

    /// <summary>
    /// The original displayed link text cannot safely
    /// be preserved by the replacement.
    /// </summary>
    UnsupportedDisplayText,

    /// <summary>
    /// The resolved destination cannot safely be
    /// represented as replacement wikilink markup.
    /// </summary>
    UnsafeReplacementTarget,

    /// <summary>
    /// The occurrence overlaps another selected
    /// wikilink modification.
    /// </summary>
    OverlappingOccurrence,

    /// <summary>
    /// The proposed replacement is identical to
    /// the original wikilink markup.
    /// </summary>
    UnchangedReplacement
}

/// <summary>
/// Represents an observed redirect that was deliberately
/// excluded from redirect bypass processing.
/// </summary>
/// <remarks>
/// Preserves the original wikilink analysis, destination
/// resolution, source positions and reason for exclusion.
///
/// This information can be used by diagnostics, processing
/// reports and future user-interface features without
/// repeating wikilink extraction or API resolution.
///
/// All source positions refer to the original article text
/// before redirect bypass processing was performed.
///
/// This model does not modify article content or perform
/// API requests.
/// </remarks>
public sealed class RedirectBypassSkip
{
    /// <summary>
    /// Initializes a skipped redirect occurrence.
    /// </summary>
    /// <param name="analysisResult">
    /// The original wikilink analysis result associated
    /// with the skipped redirect.
    /// </param>
    /// <param name="reason">
    /// The primary reason the redirect was not bypassed.
    /// </param>
    /// <param name="details">
    /// Optional additional diagnostic information
    /// describing the processing decision.
    /// </param>
    public RedirectBypassSkip(
        WikilinkAnalysisResult analysisResult,
        RedirectBypassSkipReason reason,
        string details = "")
    {
        ArgumentNullException.ThrowIfNull(analysisResult);
        ArgumentNullException.ThrowIfNull(details);

        if (!Enum.IsDefined(reason))
        {
            throw new ArgumentOutOfRangeException(
                nameof(reason));
        }

        if (!analysisResult.IsRedirect ||
            analysisResult.Resolution == null)
        {
            throw new ArgumentException(
                "A skipped redirect must contain an " +
                "observed redirect resolution.",
                nameof(analysisResult));
        }

        AnalysisResult = analysisResult;
        Resolution = analysisResult.Resolution;
        Reason = reason;
        Details = details;
    }

    #region Original analysis

    /// <summary>
    /// Gets the original wikilink analysis result.
    /// </summary>
    public WikilinkAnalysisResult AnalysisResult { get; }

    /// <summary>
    /// Gets the original wikilink occurrence, including
    /// its markup, classification and source positions.
    /// </summary>
    public WikilinkOccurrence Occurrence =>
        AnalysisResult.Occurrence;

    /// <summary>
    /// Gets the available redirect resolution.
    /// </summary>
    /// <remarks>
    /// The resolution may be incomplete, circular,
    /// ambiguous or otherwise unconfirmed.
    /// </remarks>
    public RedirectResolution Resolution { get; }

    #endregion

    #region Skip information

    /// <summary>
    /// Gets the primary reason the redirect
    /// was not bypassed.
    /// </summary>
    public RedirectBypassSkipReason Reason { get; }

    /// <summary>
    /// Gets optional additional diagnostic information
    /// associated with the processing decision.
    /// </summary>
    public string Details { get; }

    /// <summary>
    /// Gets whether additional diagnostic information
    /// was supplied.
    /// </summary>
    public bool HasDetails =>
        !string.IsNullOrWhiteSpace(Details);

    #endregion

    #region Original content

    /// <summary>
    /// Gets the complete original wikilink markup.
    /// </summary>
    public string OriginalText =>
        Occurrence.OriginalText;

    /// <summary>
    /// Gets the original, unmodified target markup.
    /// </summary>
    public string OriginalTarget =>
        Occurrence.OriginalTarget;

    /// <summary>
    /// Gets the original redirect source title without
    /// its leading colon or section fragment.
    /// </summary>
    public string SourceTitle =>
        Occurrence.TargetTitle;

    /// <summary>
    /// Gets the normalized redirect source title
    /// returned by the MediaWiki API.
    /// </summary>
    public string NormalizedSourceTitle =>
        Resolution.NormalizedTitle;

    /// <summary>
    /// Gets the original wikilink section fragment,
    /// when present.
    /// </summary>
    public string OriginalSectionFragment =>
        Occurrence.SectionFragment;

    /// <summary>
    /// Gets whether the original wikilink contained
    /// a section fragment separator.
    /// </summary>
    public bool HadSectionFragment =>
        Occurrence.HasSectionFragment;

    /// <summary>
    /// Gets whether the original wikilink contained
    /// an explicit pipe separator.
    /// </summary>
    public bool WasPiped =>
        Occurrence.IsPiped;

    #endregion

    #region Destination information

    /// <summary>
    /// Gets the destination page title observed during
    /// redirect resolution.
    /// </summary>
    /// <remarks>
    /// This value does not necessarily represent a
    /// confirmed or existing destination.
    /// </remarks>
    public string DestinationTitle =>
        Resolution.TargetTitle;

    /// <summary>
    /// Gets the destination section fragment observed
    /// during redirect resolution.
    /// </summary>
    public string RedirectSectionFragment =>
        Resolution.TargetFragment;

    /// <summary>
    /// Gets the observed destination title and
    /// section fragment, when available.
    /// </summary>
    public string FullDestination =>
        Resolution.FullTarget;

    /// <summary>
    /// Gets the destination status reported by
    /// the redirect resolution.
    /// </summary>
    public RedirectDestinationStatus DestinationStatus =>
        Resolution.DestinationStatus;

    /// <summary>
    /// Gets whether the destination page has been
    /// confirmed to exist.
    /// </summary>
    public bool TargetExists =>
        AnalysisResult.TargetExists;

    #endregion

    #region Source location

    /// <summary>
    /// Gets the zero-based starting position of the
    /// original wikilink in the article.
    /// </summary>
    public int StartIndex =>
        Occurrence.StartIndex;

    /// <summary>
    /// Gets the length of the original wikilink markup.
    /// </summary>
    public int OriginalLength =>
        Occurrence.Length;

    /// <summary>
    /// Gets the exclusive ending position of the
    /// original wikilink.
    /// </summary>
    public int EndIndex =>
        Occurrence.EndIndex;

    /// <summary>
    /// Gets the zero-based starting position of the
    /// original target within the article.
    /// </summary>
    public int TargetStartIndex =>
        Occurrence.TargetStartIndex;

    /// <summary>
    /// Gets the length of the original target markup.
    /// </summary>
    public int OriginalTargetLength =>
        Occurrence.TargetLength;

    #endregion

    #region Redirect information

    /// <summary>
    /// Gets the number of observed redirect steps.
    /// </summary>
    public int RedirectCount =>
        Resolution.RedirectCount;

    /// <summary>
    /// Gets whether multiple redirect steps were observed.
    /// </summary>
    public bool IsMultipleLevelRedirect =>
        AnalysisResult.IsMultipleLevelRedirect;

    /// <summary>
    /// Gets whether the redirect destination specifies
    /// a section fragment.
    /// </summary>
    public bool IsSectionRedirect =>
        AnalysisResult.IsSectionRedirect;

    /// <summary>
    /// Gets the effective source namespace identifier,
    /// when available.
    /// </summary>
    public int? SourceNamespace =>
        AnalysisResult.SourceNamespace;

    /// <summary>
    /// Gets the destination namespace identifier,
    /// when available.
    /// </summary>
    public int? DestinationNamespace =>
        AnalysisResult.TargetNamespace;

    #endregion
}