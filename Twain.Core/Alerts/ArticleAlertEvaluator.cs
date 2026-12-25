using Twain.Core.Parse;

namespace Twain.Core.Alerts;

/// <summary>
/// Evaluates configured alerts for an article.
/// </summary>
public static class ArticleAlertEvaluator
{
    /// <summary>
    /// Evaluates the configured alert conditions for the supplied article.
    /// </summary>
    /// <param name="article">
    /// The article being analyzed.
    /// </param>
    /// <param name="articleText">
    /// The current article text.
    /// </param>
    /// <param name="templates">
    /// The template markup extracted from the article.
    /// </param>
    /// <param name="wordCount">
    /// The number of words in the article.
    /// </param>
    /// <param name="categoryCount">
    /// The number of categories found in the article.
    /// </param>
    /// <param name="allAlertsEnabled">
    /// <see langword="true"/> when all alerts are enabled.
    /// </param>
    /// <param name="enabledAlertIds">
    /// The individually enabled alert identifiers.
    /// </param>
    /// <param name="regexTypoFixEnabled">
    /// <see langword="true"/> when regular-expression typo fixing is enabled.
    /// </param>
    /// <returns>
    /// The generated alert messages and associated article-analysis results.
    /// </returns>
    public static ArticleAlertResult Evaluate(
        Article article,
        string articleText,
        string templates,
        int wordCount,
        int categoryCount,
        bool allAlertsEnabled,
        ICollection<int> enabledAlertIds,
        bool regexTypoFixEnabled)
    {
        ArticleAlertResult result = new();

        EvaluateBasicAlerts(
            article,
            templates,
            wordCount,
            categoryCount,
            allAlertsEnabled,
            enabledAlertIds,
            result);

        EvaluateStructureAlerts(
            article,
            articleText,
            templates,
            allAlertsEnabled,
            enabledAlertIds,
            result);

        EvaluateCitationAndUrlAlerts(
            article,
            allAlertsEnabled,
            enabledAlertIds,
            result);

        EvaluateTalkAndUserAlerts(
            article,
            allAlertsEnabled,
            enabledAlertIds,
            result);

        EvaluateSicTagAlert(
            article,
            allAlertsEnabled,
            enabledAlertIds,
            regexTypoFixEnabled,
            result);

        return result;
    }

    /// <summary>
    /// Evaluates high-level article condition alerts.
    /// </summary>
    private static void EvaluateBasicAlerts(
        Article article,
        string templates,
        int wordCount,
        int categoryCount,
        bool allAlertsEnabled,
        ICollection<int> enabledAlertIds,
        ArticleAlertResult result)
    {
        if (ArticleAlertHelper.IsAlertEnabled(
                allAlertsEnabled,
                enabledAlertIds,
                ArticleAlertId.LongArticleWithStubTag) &&
            article.NameSpaceKey == Namespace.Article &&
            wordCount > Parsers.StubMaxWordCount &&
            WikiRegexes.Stub.IsMatch(templates))
        {
            result.AddAlert(
                ArticleAlertId.LongArticleWithStubTag,
                "Long article with a stub tag.");
        }

        if (ArticleAlertHelper.IsAlertEnabled(
                allAlertsEnabled,
                enabledAlertIds,
                ArticleAlertId.NoCategory) &&
            categoryCount == 0 &&
            !Namespace.IsTalk(article.Name))
        {
            result.AddAlert(
                ArticleAlertId.NoCategory,
                "No category (may be one in a template)");
        }

        if (ArticleAlertHelper.IsAlertEnabled(
                allAlertsEnabled,
                enabledAlertIds,
                ArticleAlertId.FootnotesTemplateWithManyReferences) &&
            article.NameSpaceKey == Namespace.Article &&
            article.HasMorefootnotesAndManyReferences)
        {
            result.MoreFootnotesTemplateLocations =
                Parsers.GetMoreFootnotesTemplateLocations(article.ArticleText);

            result.AddAlert(
                ArticleAlertId.FootnotesTemplateWithManyReferences,
                "Has 'No/More footnotes' template yet many references");
        }
    }

    /// <summary>
    /// Evaluates article-structure and reference-placement alerts.
    /// </summary>
    private static void EvaluateStructureAlerts(
        Article article,
        string articleText,
        string templates,
        bool allAlertsEnabled,
        ICollection<int> enabledAlertIds,
        ArticleAlertResult result)
    {
        if (ArticleAlertHelper.IsAlertEnabled(
                allAlertsEnabled,
                enabledAlertIds,
                ArticleAlertId.StartsWithHeading) &&
            article.NameSpaceKey == Namespace.Article &&
            articleText.StartsWith("=="))
        {
            result.AddAlert(
                ArticleAlertId.StartsWithHeading,
                "Starts with heading");
        }

        if (ArticleAlertHelper.IsAlertEnabled(
                allAlertsEnabled,
                enabledAlertIds,
                ArticleAlertId.UnbalancedBrackets))
        {
            result.UnbalancedBrackets =
                article.UnbalancedBrackets();

            if (result.UnbalancedBrackets.Count > 0)
            {
                result.AddAlert(
                    ArticleAlertId.UnbalancedBrackets,
                    $"Unbalanced brackets ({result.UnbalancedBrackets.Count})");
            }
        }

        if (ArticleAlertHelper.IsAlertEnabled(
                allAlertsEnabled,
                enabledAlertIds,
                ArticleAlertId.TargetlessLinks))
        {
            result.TargetlessLinks =
                article.TargetlessLinks();

            if (result.TargetlessLinks.Count > 0)
            {
                result.AddAlert(
                    ArticleAlertId.TargetlessLinks,
                    $"Links with no target ({result.TargetlessLinks.Count})");
            }
        }

        if (ArticleAlertHelper.IsAlertEnabled(
                allAlertsEnabled,
                enabledAlertIds,
                ArticleAlertId.DoublePipeLinks))
        {
            result.DoublePipeLinks =
                article.DoublepipeLinks();

            if (result.DoublePipeLinks.Count > 0)
            {
                result.AddAlert(
                    ArticleAlertId.DoublePipeLinks,
                    $"Links with double pipes ({result.DoublePipeLinks.Count})");
            }
        }

        // Preserve legacy behavior: DEFAULTSORT and See also checks remain
        // dependent on alert 10 being enabled.
        if (ArticleAlertHelper.IsAlertEnabled(
                allAlertsEnabled,
                enabledAlertIds,
                ArticleAlertId.MultipleDefaultSort) &&
            WikiRegexes.Defaultsort.Matches(templates).Count > 1)
        {
            result.AddAlert(
                ArticleAlertId.MultipleDefaultSort,
                "Multiple DEFAULTSORTs");
        }

        if (ArticleAlertHelper.IsAlertEnabled(
                allAlertsEnabled,
                enabledAlertIds,
                ArticleAlertId.SeeAlsoOutOfPlace) &&
            article.HasSeeAlsoAfterNotesReferencesOrExternalLinks)
        {
            result.AddAlert(
                ArticleAlertId.SeeAlsoOutOfPlace,
                "See also section out of place");

            AddSeeAlsoHeadingError(
                articleText,
                result.OtherErrors);
        }
    }

    /// <summary>
    /// Evaluates citation and URL-related alerts.
    /// </summary>
    private static void EvaluateCitationAndUrlAlerts(
        Article article,
        bool allAlertsEnabled,
        ICollection<int> enabledAlertIds,
        ArticleAlertResult result)
    {
        if (ArticleAlertHelper.IsAlertEnabled(
                allAlertsEnabled,
                enabledAlertIds,
                ArticleAlertId.DeadLinks))
        {
            result.DeadLinks =
                article.DeadLinks();

            if (result.DeadLinks.Any())
            {
                result.AddAlert(
                    ArticleAlertId.DeadLinks,
                    $"Dead links ({result.DeadLinks.Count})");
            }
        }

        if (ArticleAlertHelper.IsAlertEnabled(
                allAlertsEnabled,
                enabledAlertIds,
                ArticleAlertId.ReferenceAfterReferences) &&
            article.HasRefAfterReflist)
        {
            result.ReferencesAfterReflistLocations =
                Parsers.GetReferencesAfterReflistLocations(article.ArticleText);

            result.AddAlert(
                ArticleAlertId.ReferenceAfterReferences,
                @"Has a <ref> after <references/>");
        }

        if (ArticleAlertHelper.IsAlertEnabled(
                allAlertsEnabled,
                enabledAlertIds,
                ArticleAlertId.DisambiguationPageWithReferences) &&
            article.IsDisambiguationPageWithRefs)
        {
            result.DisambiguationReferenceLocations =
                article.DisambiguationReferenceLocations();

            result.AddAlert(
                ArticleAlertId.DisambiguationPageWithReferences,
                @"DAB page with <ref>s");
        }

        if (ArticleAlertHelper.IsAlertEnabled(
                allAlertsEnabled,
                enabledAlertIds,
                ArticleAlertId.UnformattedReferences) &&
            article.HasBareReferences)
        {
            result.BareReferenceLocations =
                Parsers.GetBareReferenceLocations(article.ArticleText);

            result.AddAlert(
                ArticleAlertId.UnformattedReferences,
                "Unformatted references");
        }

        if (ArticleAlertHelper.IsAlertEnabled(
                allAlertsEnabled,
                enabledAlertIds,
                ArticleAlertId.AmbiguousCitationDates))
        {
            result.AmbiguousCiteDates =
                article.AmbiguousCiteTemplateDates();

            if (result.AmbiguousCiteDates.Count > 0)
            {
                result.AddAlert(
                    ArticleAlertId.AmbiguousCitationDates,
                    $"Ambiguous citation dates ({result.AmbiguousCiteDates.Count})");
            }
        }

        if (ArticleAlertHelper.IsAlertEnabled(
                allAlertsEnabled,
                enabledAlertIds,
                ArticleAlertId.UnknownMultipleIssuesParameters))
        {
            result.UnknownMultipleIssuesParameters =
                article.UnknownMultipleIssuesParameters();

            result.UnknownMultipleIssuesParameterLocations =
               article.UnknownMultipleIssuesParameterLocations();

            if (result.UnknownMultipleIssuesParameters.Count > 0)
            {
                result.AddAlert(
                    ArticleAlertId.UnknownMultipleIssuesParameters,
                    $"Unknown parameters in Multiple issues ({result.UnknownMultipleIssuesParameters.Count}): " +
                    string.Join(
                        ", ",
                        result.UnknownMultipleIssuesParameters));
            }
        }

        if (ArticleAlertHelper.IsAlertEnabled(
                allAlertsEnabled,
                enabledAlertIds,
                ArticleAlertId.WikilinkedHeaders))
        {
            result.WikilinkedHeaders =
                article.WikiLinkedHeaders();

            if (result.WikilinkedHeaders.Count > 0)
            {
                result.AddAlert(
                    ArticleAlertId.WikilinkedHeaders,
                    $"Header(s) with wikilinks ({result.WikilinkedHeaders.Count})");
            }
        }

        if (ArticleAlertHelper.IsAlertEnabled(
                allAlertsEnabled,
                enabledAlertIds,
                ArticleAlertId.UnclosedTags))
        {
            result.UnclosedTags =
                article.UnclosedTags();

            if (result.UnclosedTags.Count > 0)
            {
                result.AddAlert(
                    ArticleAlertId.UnclosedTags,
                    $"Unclosed tag(s) ({result.UnclosedTags.Count})");
            }
        }

        if (ArticleAlertHelper.IsAlertEnabled(
                allAlertsEnabled,
                enabledAlertIds,
                ArticleAlertId.InvalidCitationParameters))
        {
            result.BadCiteParameters =
                article.BadCiteParameters();

            if (result.BadCiteParameters.Count > 0)
            {
                result.AddAlert(
                    ArticleAlertId.InvalidCitationParameters,
                    $"Invalid citation parameter(s) ({result.BadCiteParameters.Count})");
            }
        }
    }

    /// <summary>
    /// Evaluates WikiProject banner-shell and user-namespace alerts.
    /// </summary>
    private static void EvaluateTalkAndUserAlerts(
        Article article,
        bool allAlertsEnabled,
        ICollection<int> enabledAlertIds,
        ArticleAlertResult result)
    {
        if (ArticleAlertHelper.IsAlertEnabled(
                allAlertsEnabled,
                enabledAlertIds,
                ArticleAlertId.DuplicateBannerShellParameters))
        {
            result.DuplicateBannerShellParameters =
                article.DuplicateWikiProjectBannerShellParameters();

            if (result.DuplicateBannerShellParameters.Count > 0)
            {
                result.AddAlert(
                    ArticleAlertId.DuplicateBannerShellParameters,
                    $"Duplicate parameter(s) in WPBannerShell ({result.DuplicateBannerShellParameters.Count})");
            }
        }

        if (ArticleAlertHelper.IsAlertEnabled(
                allAlertsEnabled,
                enabledAlertIds,
                ArticleAlertId.UnknownWikiProjectBannerShellParameters))
        {
            result.UnknownWikiProjectBannerShellParameters =
                article.UnknownWikiProjectBannerShellParameters();

            result.UnknownWikiProjectBannerShellParameterLocations =
               article.UnknownWikiProjectBannerShellParameterLocations();

            if (result.UnknownWikiProjectBannerShellParameters.Count > 0)
            {
                result.AddAlert(
                    ArticleAlertId.UnknownWikiProjectBannerShellParameters,
                    $"Unknown parameters in WikiProject banner shell ({result.UnknownWikiProjectBannerShellParameters.Count}): " +
                    string.Join(
                        ", ",
                        result.UnknownWikiProjectBannerShellParameters));
            }
        }

        if (ArticleAlertHelper.IsAlertEnabled(
                allAlertsEnabled,
                enabledAlertIds,
                ArticleAlertId.UserSignatureOrUserSpaceLink) &&
            article.NameSpaceKey == Namespace.Article)
        {
            result.UserSignatures =
                article.UserSignature();

            if (result.UserSignatures.Count > 0)
            {
                result.AddAlert(
                    ArticleAlertId.UserSignatureOrUserSpaceLink,
                    $"Editor's signature or link to user space ({result.UserSignatures.Count})");
            }
        }
    }

    /// <summary>
    /// Evaluates the sic-tag alert.
    /// </summary>
    private static void EvaluateSicTagAlert(
        Article article,
        bool allAlertsEnabled,
        ICollection<int> enabledAlertIds,
        bool regexTypoFixEnabled,
        ArticleAlertResult result)
    {
        bool shouldEvaluate =
            allAlertsEnabled ||
            enabledAlertIds.Contains((int)ArticleAlertId.SicTag) ||
            regexTypoFixEnabled;

        if (shouldEvaluate &&
            article.HasSicTag)
        {
            result.SicTagLocations =
                Parsers.GetSicTagLocations(article.ArticleText);

            result.AddAlert(
                ArticleAlertId.SicTag,
                "Contains 'sic' tag");
        }
    }

    /// <summary>
    /// Locates the See also heading in the supplied article text and records its
    /// position for editor highlighting.
    /// </summary>
    private static void AddSeeAlsoHeadingError(
        string articleText,
        IDictionary<int, int> otherErrors)
    {
        Match seeAlsoHeading =
            WikiRegexes.Headings
                .Matches(articleText)
                .OfType<Match>()
                .FirstOrDefault(
                    heading =>
                        WikiRegexes.SeeAlso.IsMatch(
                            heading.Value));

        if (seeAlsoHeading != null &&
            !otherErrors.ContainsKey(
                seeAlsoHeading.Index))
        {
            otherErrors.Add(
                seeAlsoHeading.Index,
                seeAlsoHeading.Length);
        }
    }
}