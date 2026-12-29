using Twain.Core.API;

namespace Twain.Core.Parse.Wikilinks;

/// <summary>
/// Identifies the analysis status of an individual
/// wikilink occurrence.
/// </summary>
public enum WikilinkAnalysisStatus
{
    /// <summary>
    /// The destination has not been reliably resolved.
    /// </summary>
    Unconfirmed,

    /// <summary>
    /// Destination resolution completed successfully.
    /// </summary>
    /// <remarks>
    /// A resolved destination is not necessarily an
    /// existing page.
    /// </remarks>
    Resolved,

    /// <summary>
    /// The occurrence was deliberately excluded from
    /// destination resolution.
    /// </summary>
    Excluded,

    /// <summary>
    /// The occurrence contains unsupported syntax.
    /// </summary>
    Unsupported
}

/// <summary>
/// Associates an individual wikilink occurrence with
/// its destination resolution information.
/// </summary>
/// <remarks>
/// Preserves the original wikilink markup and source
/// positions through the associated occurrence.
///
/// This model does not modify article content or
/// perform API requests.
///
/// Multiple occurrences referencing the same title
/// may share a single redirect resolution result.
/// </remarks>
public sealed class WikilinkAnalysisResult
{
    /// <summary>
    /// Initializes the analysis result for an individual
    /// wikilink occurrence.
    /// </summary>
    /// <param name="occurrence">
    /// The original wikilink occurrence.
    /// </param>
    /// <param name="analysisStatus">
    /// The status of destination analysis.
    /// </param>
    /// <param name="resolution">
    /// The destination resolution information, when available.
    /// </param>
    public WikilinkAnalysisResult(
        WikilinkOccurrence occurrence,
        WikilinkAnalysisStatus analysisStatus,
        RedirectResolution? resolution = null)
    {
        ArgumentNullException.ThrowIfNull(occurrence);

        if (!Enum.IsDefined(analysisStatus))
        {
            throw new ArgumentOutOfRangeException(
                nameof(analysisStatus));
        }

        if (analysisStatus == WikilinkAnalysisStatus.Resolved &&
            resolution?.IsResolved != true)
        {
            throw new ArgumentException(
                "Resolved analysis requires a completed resolution.",
                nameof(resolution));
        }

        if (analysisStatus == WikilinkAnalysisStatus.Unconfirmed &&
            resolution?.IsResolved == true)
        {
            throw new ArgumentException(
                "Unconfirmed analysis cannot contain a completed resolution.",
                nameof(resolution));
        }

        if ((analysisStatus == WikilinkAnalysisStatus.Excluded ||
             analysisStatus == WikilinkAnalysisStatus.Unsupported) &&
            resolution != null)
        {
            throw new ArgumentException(
                "Excluded or unsupported occurrences cannot contain resolution information.",
                nameof(resolution));
        }

        if (resolution != null &&
            !string.Equals(
                occurrence.TargetTitle,
                resolution.OriginalTitle,
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "The resolution does not correspond to the occurrence target.",
                nameof(resolution));
        }

        Occurrence = occurrence;
        AnalysisStatus = analysisStatus;
        Resolution = resolution;
    }

    #region Original occurrence

    /// <summary>
    /// Gets the original wikilink occurrence, including
    /// its markup, classification and source positions.
    /// </summary>
    public WikilinkOccurrence Occurrence { get; }

    #endregion

    #region Resolution information

    /// <summary>
    /// Gets the destination resolution information,
    /// when available.
    /// </summary>
    public RedirectResolution? Resolution { get; }

    /// <summary>
    /// Gets the analysis status of the occurrence.
    /// </summary>
    public WikilinkAnalysisStatus AnalysisStatus { get; }

    /// <summary>
    /// Gets whether destination resolution completed
    /// with a confirmed result.
    /// </summary>
    public bool IsResolved =>
        AnalysisStatus == WikilinkAnalysisStatus.Resolved;

    /// <summary>
    /// Gets whether the occurrence was deliberately
    /// excluded from destination resolution.
    /// </summary>
    public bool IsExcluded =>
        AnalysisStatus == WikilinkAnalysisStatus.Excluded;

    /// <summary>
    /// Gets whether the occurrence contains unsupported
    /// wikilink syntax.
    /// </summary>
    public bool IsUnsupported =>
        AnalysisStatus == WikilinkAnalysisStatus.Unsupported;

    /// <summary>
    /// Gets whether the destination could not be
    /// reliably resolved.
    /// </summary>
    public bool IsUnconfirmed =>
        AnalysisStatus == WikilinkAnalysisStatus.Unconfirmed;

    /// <summary>
    /// Gets the observed destination status.
    /// </summary>
    /// <remarks>
    /// Occurrences without resolution information have
    /// an unconfirmed destination status. AnalysisStatus
    /// distinguishes excluded and unsupported occurrences
    /// from attempted but incomplete resolution.
    /// </remarks>
    public RedirectDestinationStatus DestinationStatus =>
        Resolution?.DestinationStatus ??
        RedirectDestinationStatus.Unconfirmed;

    /// <summary>
    /// Gets whether the destination page has been
    /// reliably confirmed to exist.
    /// </summary>
    public bool TargetExists =>
        IsResolved &&
        Resolution?.TargetExists == true;

    /// <summary>
    /// Gets whether the destination title was identified
    /// as invalid.
    /// </summary>
    public bool IsInvalidDestination =>
        IsResolved &&
        DestinationStatus == RedirectDestinationStatus.Invalid;

    /// <summary>
    /// Gets whether the occurrence or its resolved
    /// destination refers to an interwiki page.
    /// </summary>
    public bool IsInterwiki =>
        Occurrence.IsInterwiki ||
        Resolution?.IsInterwiki == true;

    #endregion

    #region Namespace information

    /// <summary>
    /// Gets the namespace identifier of the original
    /// wikilink target.
    /// </summary>
    /// <remarks>
    /// API-confirmed namespace information takes precedence
    /// over preliminary wikilink classification.
    /// </remarks>
    public int? SourceNamespace =>
        Resolution?.SourceNamespace ??
        Occurrence.NamespaceId;

    /// <summary>
    /// Gets the namespace identifier of the resolved
    /// destination, when available.
    /// </summary>
    public int? TargetNamespace =>
        Resolution?.TargetNamespace;

    /// <summary>
    /// Gets whether the original wikilink classification
    /// conflicts with API-confirmed source namespace
    /// information.
    /// </summary>
    public bool HasNamespaceConflict =>
        Occurrence.NamespaceId.HasValue &&
        Resolution?.SourceNamespace is int apiNamespace &&
        Occurrence.NamespaceId.Value != apiNamespace;

    /// <summary>
    /// Gets whether both the source and destination
    /// namespace identifiers are available.
    /// </summary>
    /// <remarks>
    /// Availability does not independently guarantee
    /// that preliminary source classification is correct.
    /// </remarks>
    public bool HasNamespaceInformation =>
        SourceNamespace.HasValue &&
        TargetNamespace.HasValue;

    #endregion

    #region Redirect information

    /// <summary>
    /// Gets whether an observed redirect mapping exists
    /// for the original wikilink target.
    /// </summary>
    public bool IsRedirect =>
        Resolution?.IsRedirect == true;

    /// <summary>
    /// Gets the number of observed redirect steps.
    /// </summary>
    public int RedirectCount =>
        Resolution?.RedirectCount ?? 0;

    /// <summary>
    /// Gets whether multiple redirect steps were observed.
    /// </summary>
    public bool IsMultipleLevelRedirect =>
        Resolution?.IsMultipleLevelRedirect == true;

    /// <summary>
    /// Gets whether the redirect has a confirmed
    /// missing destination.
    /// </summary>
    public bool IsBrokenRedirect =>
        Resolution?.IsBrokenRedirect == true;

    /// <summary>
    /// Gets whether a circular redirect chain was observed.
    /// </summary>
    public bool IsCircularRedirect =>
        Resolution?.IsCircular == true;

    /// <summary>
    /// Gets whether the redirect targets a specific
    /// section of a destination page.
    /// </summary>
    public bool IsSectionRedirect =>
        Resolution?.IsSectionRedirect == true;

    /// <summary>
    /// Gets whether conflicting destination section
    /// fragments were encountered during resolution.
    /// </summary>
    public bool HasAmbiguousFragment =>
        Resolution?.HasAmbiguousFragment == true;

    /// <summary>
    /// Gets whether redirect resolution was incomplete.
    /// </summary>
    public bool IsIncomplete =>
        Resolution?.IsIncomplete == true;

    /// <summary>
    /// Gets whether the redirect crosses namespace
    /// boundaries based on the available namespace
    /// information.
    /// </summary>
    public bool IsCrossNamespaceRedirect =>
        IsRedirect &&
        HasNamespaceInformation &&
        !HasNamespaceConflict &&
        SourceNamespace != TargetNamespace;

    #endregion

    #region Missing destination information

    /// <summary>
    /// Gets whether a non-redirect local page target
    /// has been confirmed to be missing.
    /// </summary>
    /// <remarks>
    /// Broken redirects, invalid titles, interwiki links
    /// and incomplete resolutions are not classified
    /// as missing non-redirect pages.
    /// </remarks>
    public bool IsMissingPage =>
        IsResolved &&
        !IsRedirect &&
        !IsInterwiki &&
        DestinationStatus == RedirectDestinationStatus.Missing;

    /// <summary>
    /// Gets whether the occurrence represents a confirmed
    /// missing local navigation destination.
    /// </summary>
    /// <remarks>
    /// Category assignments, file embeddings and special
    /// namespace links are excluded from ordinary redlink
    /// classification.
    ///
    /// This does not validate individual section anchors
    /// or reproduce MediaWiki's rendered link styling.
    /// </remarks>
    public bool IsRedlink =>
        IsMissingPage &&
        Occurrence.LinkKind == WikilinkKind.Local &&
        !HasNamespaceConflict &&
        !Occurrence.IsCategoryMembership &&
        !Occurrence.IsFileEmbedding &&
        !Occurrence.IsSpecialPage &&
        !Occurrence.IsMediaLink;

    /// <summary>
    /// Gets whether this occurrence links directly to a
    /// confirmed existing local page.
    /// </summary>
    /// <remarks>
    /// Excludes redirects, interwiki links, category memberships,
    /// file embeddings, special pages and media links.
    /// </remarks>
    public bool IsNormalWikilink =>
        IsResolved &&
        !IsRedirect &&
        !IsInterwiki &&
        DestinationStatus == RedirectDestinationStatus.Exists &&
        Occurrence.LinkKind == WikilinkKind.Local &&
        !HasNamespaceConflict &&
        !Occurrence.IsCategoryMembership &&
        !Occurrence.IsFileEmbedding &&
        !Occurrence.IsSpecialPage &&
        !Occurrence.IsMediaLink;
    #endregion
}