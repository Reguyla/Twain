using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using Twain.Core.API;
using Twain.Core.Parse;

namespace Twain.Core.Editing;

/// <summary>
/// Bypasses eligible redirected wikilinks within article
/// content using previously collected wikilink analysis.
/// </summary>
/// <remarks>
/// Preserves the original displayed link text and applies
/// replacements using the original article source positions.
///
/// Redirect resolution, wikilink extraction and site-specific
/// policy enforcement are performed outside this processor.
///
/// The processor does not perform API requests, access global
/// preferences or depend on user-interface components.
///
/// Processing decisions are recorded as structured successful
/// changes and skipped redirect occurrences.
/// </remarks>
public sealed class RedirectBypassProcessor
{
    #region Public processing

    /// <summary>
    /// Bypasses eligible redirected wikilinks within the
    /// supplied article text.
    /// </summary>
    /// <param name="articleText">
    /// The current article text to process.
    /// </param>
    /// <param name="analysis">
    /// The previously collected wikilink analysis for
    /// the supplied article text.
    /// </param>
    /// <param name="cancellationToken">
    /// A token used to cancel processing.
    /// </param>
    /// <returns>
    /// The modified article text, successful changes,
    /// skipped redirects and aggregate statistics.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// The supplied analysis does not correspond to
    /// the current article text.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// Processing was cancelled.
    /// </exception>
    public RedirectBypassResult Process(
        string articleText,
        ArticleWikilinkAnalysis analysis,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(articleText);
        ArgumentNullException.ThrowIfNull(analysis);

        cancellationToken.ThrowIfCancellationRequested();

        if (!analysis.MatchesArticleText(articleText))
        {
            throw new ArgumentException(
                "The wikilink analysis does not match " +
                "the current article text.",
                nameof(analysis));
        }

        List<RedirectBypassChange> changes = new();
        List<RedirectBypassSkip> skipped = new();

        int previousChangeEndIndex = 0;

        foreach (WikilinkAnalysisResult result
                 in analysis.Results)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Ordinary wikilinks and unconfirmed links without
            // observed redirect steps are not bypass candidates.
            if (!result.IsRedirect)
            {
                continue;
            }

            RedirectBypassSkipReason? skipReason =
                GetSkipReason(result);

            if (skipReason.HasValue)
            {
                skipped.Add(
                    new RedirectBypassSkip(
                        result,
                        skipReason.Value));

                continue;
            }

            WikilinkOccurrence occurrence =
                result.Occurrence;

            if (occurrence.StartIndex <
                previousChangeEndIndex)
            {
                skipped.Add(
                    new RedirectBypassSkip(
                        result,
                        RedirectBypassSkipReason
                            .OverlappingOccurrence));

                continue;
            }

            if (!TryCreateReplacement(
                    result,
                    out string replacementText,
                    out string replacementTarget,
                    out RedirectBypassSkipReason
                        replacementSkipReason))
            {
                skipped.Add(
                    new RedirectBypassSkip(
                        result,
                        replacementSkipReason));

                continue;
            }

            if (string.Equals(
                    occurrence.OriginalText,
                    replacementText,
                    StringComparison.Ordinal))
            {
                skipped.Add(
                    new RedirectBypassSkip(
                        result,
                        RedirectBypassSkipReason
                            .UnchangedReplacement));

                continue;
            }

            RedirectBypassChange change = new(
                result,
                replacementText,
                replacementTarget);

            changes.Add(change);

            previousChangeEndIndex =
                change.EndIndex;
        }

        cancellationToken.ThrowIfCancellationRequested();

        string modifiedText = ApplyChanges(
            articleText,
            changes,
            cancellationToken);

        RedirectBypassResult processingResult = new(
            articleText,
            modifiedText,
            changes,
            skipped);

        cancellationToken.ThrowIfCancellationRequested();

        return processingResult;
    }

    #endregion

    #region Redirect eligibility

    /// <summary>
    /// Determines whether an observed redirect is
    /// unsuitable for automatic bypassing.
    /// </summary>
    /// <remarks>
    /// Returns the primary exclusion reason when
    /// multiple exclusion conditions are present.
    ///
    /// Resolution failures are evaluated before
    /// namespace and wikilink syntax restrictions.
    /// </remarks>
    private static RedirectBypassSkipReason? GetSkipReason(
        WikilinkAnalysisResult result)
    {
        RedirectResolution? resolution =
            result.Resolution;

        if (resolution == null)
        {
            return RedirectBypassSkipReason
                .UnconfirmedResolution;
        }

        if (result.IsCircularRedirect)
        {
            return RedirectBypassSkipReason
                .CircularRedirect;
        }

        if (result.HasAmbiguousFragment)
        {
            return RedirectBypassSkipReason
                .AmbiguousFragment;
        }

        if (result.IsIncomplete)
        {
            return RedirectBypassSkipReason
                .IncompleteResolution;
        }

        if (result.IsBrokenRedirect)
        {
            return RedirectBypassSkipReason
                .BrokenRedirect;
        }

        if (result.IsInvalidDestination)
        {
            return RedirectBypassSkipReason
                .InvalidDestination;
        }

        if (result.IsInterwiki)
        {
            return RedirectBypassSkipReason
                .InterwikiDestination;
        }

        if (!result.IsResolved ||
            !result.TargetExists)
        {
            return RedirectBypassSkipReason
                .UnconfirmedResolution;
        }

        if (result.HasNamespaceConflict)
        {
            return RedirectBypassSkipReason
                .NamespaceConflict;
        }

        if (!result.HasNamespaceInformation)
        {
            return RedirectBypassSkipReason
                .UnknownNamespace;
        }

        if (result.IsCrossNamespaceRedirect)
        {
            return RedirectBypassSkipReason
                .CrossNamespaceRedirect;
        }

        WikilinkOccurrence occurrence =
            result.Occurrence;

        if (occurrence.LinkKind != WikilinkKind.Local)
        {
            return RedirectBypassSkipReason
                .UnsupportedLinkKind;
        }

        if (occurrence.IsCategoryMembership)
        {
            return RedirectBypassSkipReason
                .CategoryMembership;
        }

        if (occurrence.IsFileEmbedding)
        {
            return RedirectBypassSkipReason
                .FileEmbedding;
        }

        if (occurrence.IsSpecialPage ||
            result.SourceNamespace == Namespace.Special ||
            result.TargetNamespace == Namespace.Special)
        {
            return RedirectBypassSkipReason
                .SpecialPage;
        }

        if (occurrence.IsMediaLink ||
            result.SourceNamespace == Namespace.Media ||
            result.TargetNamespace == Namespace.Media)
        {
            return RedirectBypassSkipReason
                .MediaLink;
        }

        // Category and file links must retain the leading
        // colon that prevents membership or embedding.
        if (!occurrence.HasLeadingColon)
        {
            if (result.SourceNamespace == Namespace.Category)
            {
                return RedirectBypassSkipReason
                    .CategoryMembership;
            }

            if (result.SourceNamespace == Namespace.File)
            {
                return RedirectBypassSkipReason
                    .FileEmbedding;
            }
        }

        if (occurrence.IsPiped &&
            string.IsNullOrWhiteSpace(
                occurrence.DisplayText))
        {
            return RedirectBypassSkipReason
                .EmptyPipe;
        }

        if (occurrence.IsNested)
        {
            return RedirectBypassSkipReason
                .NestedWikilink;
        }

        if (occurrence.HasNestedLinks)
        {
            return RedirectBypassSkipReason
                .ContainsNestedWikilinks;
        }

        // The combined behavior of an explicit source
        // fragment and a redirect destination fragment
        // is not assumed to be interchangeable.
        if (occurrence.HasSectionFragment &&
            !string.IsNullOrEmpty(
                resolution.TargetFragment))
        {
            return RedirectBypassSkipReason
                .ConflictingSectionFragments;
        }

        return null;
    }

    #endregion

    #region Replacement construction

    /// <summary>
    /// Attempts to construct replacement wikilink markup
    /// while preserving the original displayed link text.
    /// </summary>
    private static bool TryCreateReplacement(
        WikilinkAnalysisResult result,
        out string replacementText,
        out string replacementTarget,
        out RedirectBypassSkipReason skipReason)
    {
        replacementText = string.Empty;
        replacementTarget = string.Empty;

        skipReason =
            RedirectBypassSkipReason
                .UnsafeReplacementTarget;

        RedirectResolution? resolution =
            result.Resolution;

        if (resolution == null)
        {
            skipReason =
                RedirectBypassSkipReason
                    .UnconfirmedResolution;

            return false;
        }

        if (!TryCreateReplacementTarget(
                result.Occurrence,
                resolution,
                out replacementTarget))
        {
            return false;
        }

        if (!TryGetDisplayText(
                result.Occurrence,
                out string displayText))
        {
            skipReason =
                RedirectBypassSkipReason
                    .UnsupportedDisplayText;

            return false;
        }

        // Always retain an explicit display label.
        // Redundant pipe simplification belongs to
        // the existing wikilink formatting operations.
        replacementText =
            $"[[{replacementTarget}|{displayText}]]";

        return true;
    }

    /// <summary>
    /// Attempts to construct the replacement target,
    /// preserving leading-colon behavior and applicable
    /// section fragments.
    /// </summary>
    private static bool TryCreateReplacementTarget(
        WikilinkOccurrence occurrence,
        RedirectResolution resolution,
        out string replacementTarget)
    {
        replacementTarget = string.Empty;

        string destinationTitle =
            resolution.TargetTitle;

        if (!IsSafeDestinationTitle(destinationTitle))
        {
            return false;
        }

        string fragment = string.Empty;

        bool includeFragment = false;

        if (occurrence.HasSectionFragment)
        {
            fragment =
                occurrence.SectionFragment;

            includeFragment = true;
        }
        else if (!string.IsNullOrEmpty(
                     resolution.TargetFragment))
        {
            fragment =
                resolution.TargetFragment;

            includeFragment = true;
        }

        if (includeFragment &&
            !IsSafeSectionFragment(fragment))
        {
            return false;
        }

        StringBuilder target = new();

        // Preserve the original leading colon rather
        // than deriving it from the destination title.
        if (occurrence.HasLeadingColon)
        {
            target.Append(':');
        }

        target.Append(destinationTitle);

        if (includeFragment)
        {
            target.Append('#');
            target.Append(fragment);
        }

        replacementTarget =
            target.ToString();

        return true;
    }

    #endregion

    #region Display text preservation

    /// <summary>
    /// Attempts to obtain the original displayed link text
    /// in a form suitable for explicit piped markup.
    /// </summary>
    /// <remarks>
    /// Existing explicit display labels are retained
    /// without normalization.
    ///
    /// Unpiped links requiring MediaWiki-specific display
    /// normalization are conservatively excluded.
    /// </remarks>
    private static bool TryGetDisplayText(
        WikilinkOccurrence occurrence,
        out string displayText)
    {
        displayText = string.Empty;

        if (occurrence.IsPiped)
        {
            if (!IsSafeExplicitDisplayText(
                    occurrence.DisplayText))
            {
                return false;
            }

            displayText =
                occurrence.DisplayText;

            return true;
        }

        // The rendered label of an unpiped section link
        // requires additional MediaWiki behavior checks.
        if (occurrence.HasSectionFragment)
        {
            return false;
        }

        string originalTarget =
            occurrence.OriginalTarget;

        if (occurrence.HasLeadingColon)
        {
            originalTarget =
                originalTarget.TrimStart();

            if (!originalTarget.StartsWith(
                    ":",
                    StringComparison.Ordinal))
            {
                return false;
            }

            originalTarget =
                originalTarget[1..];
        }

        // Do not assume that MediaWiki renders normalized
        // or encoded title syntax as its literal text.
        if (!string.Equals(
                originalTarget,
                originalTarget.Trim(),
                StringComparison.Ordinal))
        {
            return false;
        }

        if (!IsSafeImplicitDisplayText(originalTarget))
        {
            return false;
        }

        displayText =
            originalTarget;

        return true;
    }

    /// <summary>
    /// Determines whether an existing explicit display
    /// label can safely be retained.
    /// </summary>
    private static bool IsSafeExplicitDisplayText(
        string displayText)
    {
        if (string.IsNullOrWhiteSpace(displayText))
        {
            return false;
        }

        if (displayText.Contains(
                "[[",
                StringComparison.Ordinal) ||
            displayText.Contains(
                "]]",
                StringComparison.Ordinal))
        {
            return false;
        }

        // Additional pipes and dynamic markup require
        // more complete wikitext interpretation.
        if (displayText.IndexOfAny(
                new[] { '|', '{', '}', '<', '>' }) >= 0)
        {
            return false;
        }

        foreach (char character in displayText)
        {
            if (char.IsControl(character))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Determines whether an implicit link label can
    /// safely be converted to explicit display text.
    /// </summary>
    private static bool IsSafeImplicitDisplayText(
        string displayText)
    {
        if (!IsSafeExplicitDisplayText(displayText))
        {
            return false;
        }

        // These characters may be normalized, decoded
        // or interpreted differently in a title and an
        // explicit display label.
        if (displayText.IndexOfAny(
                new[]
                {
                    '_', '%', '&', '#',
                    '[', ']', '\''
                }) >= 0)
        {
            return false;
        }

        if (displayText.Contains(
                "  ",
                StringComparison.Ordinal))
        {
            return false;
        }

        return true;
    }

    #endregion

    #region Target validation

    /// <summary>
    /// Determines whether a resolved destination title
    /// can safely be inserted into wikilink target markup.
    /// </summary>
    /// <remarks>
    /// This is a conservative markup validation check,
    /// not a complete MediaWiki title validator.
    /// </remarks>
    private static bool IsSafeDestinationTitle(
        string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return false;
        }

        if (!string.Equals(
                title,
                title.Trim(),
                StringComparison.Ordinal))
        {
            return false;
        }

        if (title.StartsWith(
                ":",
                StringComparison.Ordinal) ||
            title.StartsWith(
                "/",
                StringComparison.Ordinal) ||
            title.StartsWith(
                "../",
                StringComparison.Ordinal))
        {
            return false;
        }

        if (title.IndexOfAny(
                new[]
                {
                    '[', ']', '{', '}', '|',
                    '<', '>', '#', '&', '%'
                }) >= 0)
        {
            return false;
        }

        foreach (char character in title)
        {
            if (char.IsControl(character))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Determines whether a section fragment can safely
    /// be included in replacement wikilink markup.
    /// </summary>
    /// <remarks>
    /// Does not verify that the referenced section exists.
    /// </remarks>
    private static bool IsSafeSectionFragment(
        string fragment)
    {
        if (string.IsNullOrWhiteSpace(fragment))
        {
            return false;
        }

        if (fragment.IndexOfAny(
                new[]
                {
                    '[', ']', '{', '}', '|',
                    '<', '>', '#', '&', '%'
                }) >= 0)
        {
            return false;
        }

        foreach (char character in fragment)
        {
            if (char.IsControl(character))
            {
                return false;
            }
        }

        return true;
    }

    #endregion

    #region Article modification

    /// <summary>
    /// Applies successful replacements using their
    /// original article source positions.
    /// </summary>
    /// <remarks>
    /// Reconstructs the article in source order so that
    /// changes in replacement length cannot invalidate
    /// the positions of subsequent occurrences.
    ///
    /// All content outside the recorded replacement
    /// ranges is preserved without modification.
    /// </remarks>
    private static string ApplyChanges(
        string articleText,
        IReadOnlyList<RedirectBypassChange> changes,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (changes.Count == 0)
        {
            return articleText;
        }

        StringBuilder modifiedText = new(
            articleText.Length);

        int currentPosition = 0;

        foreach (RedirectBypassChange change in changes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            int unchangedLength =
                change.StartIndex - currentPosition;

            modifiedText.Append(
                articleText,
                currentPosition,
                unchangedLength);

            modifiedText.Append(
                change.ReplacementText);

            currentPosition =
                change.EndIndex;
        }

        modifiedText.Append(
            articleText,
            currentPosition,
            articleText.Length - currentPosition);

        cancellationToken.ThrowIfCancellationRequested();

        return modifiedText.ToString();
    }

    #endregion
}