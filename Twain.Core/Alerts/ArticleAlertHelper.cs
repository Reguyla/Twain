namespace Twain.Core.Alerts;

/// <summary>
/// Identifies the article alerts supported by the article alert system.
/// </summary>
/// <remarks>
/// Numeric values are explicitly assigned to preserve compatibility with
/// existing alert preference values.
/// </remarks>
public enum ArticleAlertId
{
    AmbiguousCitationDates = 1,
    SicTag = 2,
    DisambiguationPageWithReferences = 3,
    DeadLinks = 4,
    DuplicateBannerShellParameters = 5,
    ReferenceAfterReferences = 6,
    FootnotesTemplateWithManyReferences = 7,
    WikilinkedHeaders = 8,
    InvalidCitationParameters = 9,
    DoublePipeLinks = 10,
    TargetlessLinks = 11,
    LongArticleWithStubTag = 12,
    MultipleDefaultSort = 13,
    NoCategory = 14,
    SeeAlsoOutOfPlace = 15,
    StartsWithHeading = 16,
    UnbalancedBrackets = 17,
    UnclosedTags = 18,
    UnformattedReferences = 19,
    UnknownMultipleIssuesParameters = 20,
    UnknownWikiProjectBannerShellParameters = 21,
    UserSignatureOrUserSpaceLink = 22
}

/// <summary>
/// Provides shared helpers for evaluating article alert configuration.
/// </summary>
public static class ArticleAlertHelper
{
    /// <summary>
    /// Determines whether the specified article alert is enabled.
    /// </summary>
    /// <param name="allAlertsEnabled">
    /// <see langword="true"/> when all article alerts are enabled.
    /// </param>
    /// <param name="enabledAlertIds">
    /// The individually enabled article alert identifiers.
    /// </param>
    /// <param name="alertId">
    /// The alert identifier to evaluate.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the alert should be evaluated; otherwise,
    /// <see langword="false"/>.
    /// </returns>
    public static bool IsAlertEnabled(
        bool allAlertsEnabled,
        ICollection<int> enabledAlertIds,
        ArticleAlertId alertId)
    {
        return allAlertsEnabled ||
            enabledAlertIds.Contains((int)alertId);
    }

    /// <summary>
    /// Gets the definitions of all supported article alerts.
    /// </summary>
    public static IReadOnlyDictionary<ArticleAlertId, ArticleAlertDefinition>
        AlertDefinitions
    { get; } = CreateAlertDefinitions();

    /// <summary>
    /// Creates the centralized collection of article alert definitions.
    /// </summary>
    private static IReadOnlyDictionary<ArticleAlertId, ArticleAlertDefinition>
        CreateAlertDefinitions()
    {
        return GetErrorDefinitions()
            .Concat(GetWarningDefinitions())
            .Concat(GetInformationDefinitions())
            .Concat(GetHintDefinitions())
            .OrderBy(definition => definition.Id)
            .ToDictionary(definition => definition.Id);
    }

    /// <summary>
    /// Gets alerts representing potential article structure errors.
    /// </summary>
    private static IEnumerable<ArticleAlertDefinition>
        GetErrorDefinitions()
    {
        return
        [
            new(
            ArticleAlertId.UnbalancedBrackets,
            "Unbalanced brackets",
            ArticleAlertSeverity.Error),

        new(
            ArticleAlertId.UnclosedTags,
            "Unclosed tags",
            ArticleAlertSeverity.Error),

        new(
            ArticleAlertId.TargetlessLinks,
            "Links with no target",
            ArticleAlertSeverity.Error),

        new(
            ArticleAlertId.DoublePipeLinks,
            "Links with double pipes",
            ArticleAlertSeverity.Error)
        ];
    }

    /// <summary>
    /// Gets alerts representing potential problems requiring
    /// editorial review.
    /// </summary>
    private static IEnumerable<ArticleAlertDefinition>
        GetWarningDefinitions()
    {
        return
        [
            new(
            ArticleAlertId.AmbiguousCitationDates,
            "Ambiguous citation dates",
            ArticleAlertSeverity.Warning),

        new(
            ArticleAlertId.DeadLinks,
            "Dead links",
            ArticleAlertSeverity.Warning),

        new(
            ArticleAlertId.DuplicateBannerShellParameters,
            "Duplicate parameters in WPBannerShell",
            ArticleAlertSeverity.Warning),

        new(
            ArticleAlertId.ReferenceAfterReferences,
            "Has <ref> after </references>",
            ArticleAlertSeverity.Warning),

        new(
            ArticleAlertId.InvalidCitationParameters,
            "Invalid citation parameters",
            ArticleAlertSeverity.Warning),

        new(
            ArticleAlertId.MultipleDefaultSort,
            "Multiple DEFAULTSORT",
            ArticleAlertSeverity.Warning),

        new(
            ArticleAlertId.UnknownMultipleIssuesParameters,
            "Unknown parameters in multiple issues",
            ArticleAlertSeverity.Warning),

        new(
            ArticleAlertId.UnknownWikiProjectBannerShellParameters,
            "Unknown parameters in WikiProject banner shell",
            ArticleAlertSeverity.Warning)
        ];
    }

    /// <summary>
    /// Gets informational alerts representing editorial
    /// and article maintenance considerations.
    /// </summary>
    private static IEnumerable<ArticleAlertDefinition>
        GetInformationDefinitions()
    {
        return
        [
            new(
            ArticleAlertId.DisambiguationPageWithReferences,
            "DAB page with <ref>s",
            ArticleAlertSeverity.Information),

        new(
            ArticleAlertId.FootnotesTemplateWithManyReferences,
            "Has 'No/More footnotes' template yet many references",
            ArticleAlertSeverity.Information),

        new(
            ArticleAlertId.WikilinkedHeaders,
            "Headers with wikilinks",
            ArticleAlertSeverity.Information),

        new(
            ArticleAlertId.LongArticleWithStubTag,
            "Long article with stub tag",
            ArticleAlertSeverity.Information),

        new(
            ArticleAlertId.NoCategory,
            "No category (may be one in a template)",
            ArticleAlertSeverity.Information),

        new(
            ArticleAlertId.SeeAlsoOutOfPlace,
            "See also section out of place",
            ArticleAlertSeverity.Information),

        new(
            ArticleAlertId.StartsWithHeading,
            "Starts with heading",
            ArticleAlertSeverity.Information),

        new(
            ArticleAlertId.UnformattedReferences,
            "Unformatted references",
            ArticleAlertSeverity.Information),

        new(
            ArticleAlertId.UserSignatureOrUserSpaceLink,
            "Editor's signature or link to user space",
            ArticleAlertSeverity.Information)
        ];
    }

    /// <summary>
    /// Gets alerts providing additional editorial guidance.
    /// </summary>
    private static IEnumerable<ArticleAlertDefinition>
        GetHintDefinitions()
    {
        return
        [
            new(
            ArticleAlertId.SicTag,
            "Contains 'sic' tag",
            ArticleAlertSeverity.Hint)
        ];
    }

    /// <summary>
    /// Gets the user-facing descriptions of all supported article alerts.
    /// </summary>
    /// <remarks>
    /// Derived from the centralized alert definitions to support existing
    /// consumers of the alert descriptions.
    /// </remarks>
    public static IReadOnlyDictionary<ArticleAlertId, string>
        AlertDescriptions
    { get; } =
        AlertDefinitions.ToDictionary(
            entry => entry.Key,
            entry => entry.Value.Description);

    /// <summary>
    /// Resolves the enabled alert identifiers from the available and stored
    /// alert preference identifiers.
    /// </summary>
    /// <param name="availableAlertIds">
    /// The alert identifiers currently available to the application.
    /// </param>
    /// <param name="selectedAlertIds">
    /// The stored selected alert identifiers.
    /// </param>
    /// <returns>
    /// The explicitly enabled alert identifiers. When the stored selection is
    /// empty, all available alerts are returned to preserve the legacy default.
    /// </returns>
    public static List<int> ResolveEnabledAlertIds(
        IEnumerable<int> availableAlertIds,
        IEnumerable<int> selectedAlertIds)
    {
        ArgumentNullException.ThrowIfNull(availableAlertIds);
        ArgumentNullException.ThrowIfNull(selectedAlertIds);

        List<int> available =
            availableAlertIds
                .Distinct()
                .ToList();

        List<int> selected =
            selectedAlertIds
                .Distinct()
                .ToList();

        return selected.Count == 0
            ? available
            : selected;
    }

    /// <summary>
    /// Resolves the enabled alert identifiers while distinguishing
    /// an unconfigured selection from an explicitly empty selection.
    /// </summary>
    public static List<int> ResolveEnabledAlertIds(
        IEnumerable<int> availableAlertIds,
        IEnumerable<int> selectedAlertIds,
        bool preferencesConfigured)
    {
        ArgumentNullException.ThrowIfNull(availableAlertIds);
        ArgumentNullException.ThrowIfNull(selectedAlertIds);

        List<int> selected =
            selectedAlertIds.Distinct().ToList();

        if (!preferencesConfigured && selected.Count == 0)
        {
            return availableAlertIds.Distinct().ToList();
        }

        return selected;
    }

    /// <summary>
    /// Determines whether an alert is enabled while respecting
    /// explicitly configured empty selections.
    /// </summary>
    public static bool IsAlertEnabled(
        IReadOnlyCollection<int> enabledAlertIds,
        int alertId,
        bool preferencesConfigured)
    {
        ArgumentNullException.ThrowIfNull(enabledAlertIds);

        return (!preferencesConfigured && enabledAlertIds.Count == 0) ||
            enabledAlertIds.Contains(alertId);
    }

    /// <summary>
    /// Determines whether an alert should be selected from the stored alert
    /// preference identifiers.
    /// </summary>
    /// <remarks>
    /// An empty stored selection represents the legacy default in which every
    /// available alert is enabled.
    /// </remarks>
    public static bool IsAlertEnabled(
        IReadOnlyCollection<int> enabledAlertIds,
        int alertId)
    {
        ArgumentNullException.ThrowIfNull(enabledAlertIds);

        return enabledAlertIds.Count == 0 ||
            enabledAlertIds.Contains(alertId);
    }
}