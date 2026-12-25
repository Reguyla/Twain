namespace Twain.Core.Alerts;

/// <summary>
/// Contains the results produced by article alert evaluation.
/// </summary>
public sealed class ArticleAlertResult
{
    /// <summary>
    /// Gets the alert messages generated for the article.
    /// </summary>
    /// <remarks>
    /// Retained for compatibility with existing consumers.
    /// New consumers should use <see cref="DetectedAlerts"/>.
    /// </remarks>
    public List<string> Alerts { get; } = new();

    /// <summary>
    /// Stores the structured alerts detected during article evaluation.
    /// </summary>
    private readonly List<DetectedArticleAlert>
        _detectedAlerts = new();

    /// <summary>
    /// Shared empty collection for alerts without source locations.
    /// </summary>
    private static readonly IReadOnlyDictionary<int, int>
        EmptyLocations =
            new System.Collections.ObjectModel.ReadOnlyDictionary<int, int>(
                new Dictionary<int, int>());

    /// <summary>
    /// Gets the structured alerts detected in the article.
    /// </summary>
    public IReadOnlyList<DetectedArticleAlert> DetectedAlerts =>
        _detectedAlerts;

    /// <summary>
    /// Records a detected article alert while maintaining
    /// compatibility with existing alert message consumers.
    /// </summary>
    /// <param name="alertId">
    /// The identifier of the detected alert.
    /// </param>
    /// <param name="message">
    /// The user-facing alert message.
    /// </param>
    internal void AddAlert(
        ArticleAlertId alertId,
        string message)
    {
        ArticleAlertDefinition definition =
            ArticleAlertHelper.AlertDefinitions[alertId];

        _detectedAlerts.Add(
            new DetectedArticleAlert(
                definition,
                message));

        Alerts.Add(message);
    }

    /// <summary>
    /// Gets unbalanced-bracket positions keyed by character offset, with the
    /// associated highlight length.
    /// </summary>
    public Dictionary<int, int> UnbalancedBrackets { get; internal set; } =
        new();

    /// <summary>
    /// Gets targetless-link positions keyed by character offset, with the
    /// associated highlight length.
    /// </summary>
    public Dictionary<int, int> TargetlessLinks { get; internal set; } =
        new();

    /// <summary>
    /// Gets double-pipe-link positions keyed by character offset, with the
    /// associated highlight length.
    /// </summary>
    public Dictionary<int, int> DoublePipeLinks { get; internal set; } =
        new();

    /// <summary>
    /// Gets additional article-structure error positions keyed by character
    /// offset, with the associated highlight length.
    /// </summary>
    public Dictionary<int, int> OtherErrors { get; internal set; } =
        new();

    /// <summary>
    /// Gets dead-link positions keyed by character offset, with the associated
    /// highlight length.
    /// </summary>
    public Dictionary<int, int> DeadLinks { get; internal set; } =
        new();

    /// <summary>
    /// Gets ambiguous citation-date positions keyed by character offset, with
    /// the associated highlight length.
    /// </summary>
    public Dictionary<int, int> AmbiguousCiteDates { get; internal set; } =
        new();

    /// <summary>
    /// Gets wikilinked-header positions keyed by character offset, with the
    /// associated highlight length.
    /// </summary>
    public Dictionary<int, int> WikilinkedHeaders { get; internal set; } =
        new();

    /// <summary>
    /// Gets unclosed-tag positions keyed by character offset, with the
    /// associated highlight length.
    /// </summary>
    public Dictionary<int, int> UnclosedTags { get; internal set; } =
        new();

    /// <summary>
    /// Source locations of SIC and Typo markers in the article.
    /// </summary>
    public Dictionary<int, int> SicTagLocations { get; set; } = new();

    /// <summary>
    /// Locations of references found on disambiguation pages.
    /// </summary>
    public Dictionary<int, int> DisambiguationReferenceLocations { get; set; } = new();

    /// <summary>
    /// Locations of No/More footnotes maintenance templates
    /// on articles containing more than four references.
    /// </summary>
    public Dictionary<int, int> MoreFootnotesTemplateLocations { get; set; } = new();

    /// <summary>
    /// Locations of unformatted references in the article.
    /// </summary>
    public Dictionary<int, int> BareReferenceLocations { get; set; } = new();

    /// <summary>
    /// Locations of references appearing after the references-display template.
    /// </summary>
    public Dictionary<int, int> ReferencesAfterReflistLocations { get; set; } = new();

    /// <summary>
    /// Gets invalid citation-parameter positions keyed by character offset,
    /// with the associated highlight length.
    /// </summary>
    public Dictionary<int, int> BadCiteParameters { get; internal set; } =
        new();

    /// <summary>
    /// Locations of unknown parameters in Multiple issues templates.
    /// </summary>
    public Dictionary<int, int> UnknownMultipleIssuesParameterLocations
    {
        get;
        set;
    } = new();

    /// <summary>
    /// Locations of unknown parameters in WikiProject banner shell templates.
    /// </summary>
    public Dictionary<int, int> UnknownWikiProjectBannerShellParameterLocations
    {
        get;
        set;
    } = new();

    /// <summary>
    /// Gets duplicate WikiProject banner-shell parameter positions keyed by
    /// character offset, with the associated highlight length.
    /// </summary>
    public Dictionary<int, int> DuplicateBannerShellParameters { get; internal set; } =
        new();

    /// <summary>
    /// Gets editor-signature or user-space-link positions keyed by character
    /// offset, with the associated highlight length.
    /// </summary>
    public Dictionary<int, int> UserSignatures { get; internal set; } =
        new();

    /// <summary>
    /// Gets unknown parameters found in Multiple issues templates.
    /// </summary>
    public List<string> UnknownMultipleIssuesParameters { get; internal set; } =
        new();

    /// <summary>
    /// Gets unknown parameters found in WikiProject banner-shell templates.
    /// </summary>
    public List<string> UnknownWikiProjectBannerShellParameters { get; internal set; } =
        new();

    /// <summary>
    /// Gets the detected source locations associated
    /// with the specified article alert.
    /// </summary>
    /// <param name="alertId">
    /// The identifier of the article alert.
    /// </param>
    /// <returns>
    /// A read-only view of the detected source locations,
    /// or an empty dictionary if no locations are available.
    /// </returns>
    public IReadOnlyDictionary<int, int> GetAlertLocations(
        ArticleAlertId alertId)
    {
        return alertId switch
        {
            ArticleAlertId.UnbalancedBrackets =>
                UnbalancedBrackets,

            ArticleAlertId.TargetlessLinks =>
                TargetlessLinks,

            ArticleAlertId.DoublePipeLinks =>
                DoublePipeLinks,

            ArticleAlertId.DeadLinks =>
                DeadLinks,

            ArticleAlertId.AmbiguousCitationDates =>
                AmbiguousCiteDates,

            ArticleAlertId.InvalidCitationParameters =>
                BadCiteParameters,

            ArticleAlertId.UnclosedTags =>
                UnclosedTags,

            ArticleAlertId.WikilinkedHeaders =>
                WikilinkedHeaders,

            ArticleAlertId.DuplicateBannerShellParameters =>
                DuplicateBannerShellParameters,

            ArticleAlertId.UnknownMultipleIssuesParameters =>
                UnknownMultipleIssuesParameterLocations,

            ArticleAlertId.UnknownWikiProjectBannerShellParameters =>
                UnknownWikiProjectBannerShellParameterLocations,

            ArticleAlertId.SeeAlsoOutOfPlace =>
                OtherErrors,

            ArticleAlertId.UserSignatureOrUserSpaceLink =>
                UserSignatures,

            ArticleAlertId.SicTag =>
                SicTagLocations,

            ArticleAlertId.DisambiguationPageWithReferences =>
                DisambiguationReferenceLocations,

            ArticleAlertId.UnformattedReferences =>
                BareReferenceLocations,

            ArticleAlertId.ReferenceAfterReferences =>
                ReferencesAfterReflistLocations,

            ArticleAlertId.FootnotesTemplateWithManyReferences =>
                MoreFootnotesTemplateLocations,

            _ => EmptyLocations
        };
    }

    /// <summary>
    /// Creates diagnostic markers for detected article alerts
    /// that have valid source locations.
    /// </summary>
    /// <param name="articleTextLength">
    /// The length of the evaluated article text.
    /// </param>
    /// <returns>
    /// Diagnostic markers ordered by source location
    /// and severity.
    /// </returns>
    public IReadOnlyList<ArticleAlertMarker> GetAlertMarkers(
        int articleTextLength)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(
            articleTextLength);

        List<ArticleAlertMarker> markers = new();

        foreach (DetectedArticleAlert alert in DetectedAlerts)
        {
            foreach (var location in GetAlertLocations(alert.Id))
            {
                int offset = location.Key;
                int length = location.Value;

                // Ignore invalid or unsupported source locations.
                if (offset < 0 ||
                    length <= 0 ||
                    offset >= articleTextLength ||
                    length > articleTextLength - offset)
                {
                    continue;
                }

                markers.Add(
                    new ArticleAlertMarker(
                        alert.Id,
                        alert.Severity,
                        alert.Message,
                        offset,
                        length));
            }
        }

        return markers
            .OrderBy(marker => marker.Offset)
            .ThenBy(marker => marker.Severity)
            .ThenBy(marker => marker.AlertId)
            .ToArray();
    }
}