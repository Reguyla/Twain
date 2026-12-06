using System;
using Twain.Core.API;
using Twain.Core.Parse;

namespace Twain.Core.Editing;

/// <summary>
/// Represents an individual wikilink modification performed
/// while bypassing a redirect within article content.
/// </summary>
/// <remarks>
/// Preserves the original wikilink occurrence, destination
/// resolution, replacement markup and original source positions.
///
/// Provides structured change information for edit summaries,
/// diagnostics, article statistics and future processing reports.
///
/// All source positions refer to the original article text
/// before redirect bypassing was performed.
///
/// This model does not modify article content or perform
/// API requests.
/// </remarks>
public sealed class RedirectBypassChange
{
    /// <summary>
    /// Initializes an individual redirect bypass change.
    /// </summary>
    /// <param name="analysisResult">
    /// The original wikilink analysis result associated
    /// with the modification.
    /// </param>
    /// <param name="replacementText">
    /// The complete replacement wikilink markup.
    /// </param>
    /// <param name="replacementTarget">
    /// The replacement target markup, including any leading
    /// colon or section fragment.
    /// </param>
    /// <remarks>
    /// The caller is responsible for determining whether
    /// the replacement preserves the intended wikilink
    /// behavior and satisfies site-specific policies.
    /// </remarks>
    public RedirectBypassChange(
        WikilinkAnalysisResult analysisResult,
        string replacementText,
        string replacementTarget)
    {
        ArgumentNullException.ThrowIfNull(analysisResult);
        ArgumentException.ThrowIfNullOrWhiteSpace(
            replacementText);
        ArgumentException.ThrowIfNullOrWhiteSpace(
            replacementTarget);

        if (!analysisResult.IsResolved ||
            !analysisResult.IsRedirect ||
            analysisResult.Resolution == null ||
            !analysisResult.TargetExists)
        {
            throw new ArgumentException(
                "A redirect bypass change requires a " +
                "resolved redirect with an existing destination.",
                nameof(analysisResult));
        }

        if (!replacementText.StartsWith(
                "[[", StringComparison.Ordinal) ||
            !replacementText.EndsWith(
                "]]", StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "The replacement must contain complete " +
                "wikilink markup.",
                nameof(replacementText));
        }

        string expectedPrefix =
            $"[[{replacementTarget}|";

        string expectedUnpipedLink =
            $"[[{replacementTarget}]]";

        if (!replacementText.StartsWith(
                expectedPrefix,
                StringComparison.Ordinal) &&
            !string.Equals(
                replacementText,
                expectedUnpipedLink,
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "The replacement wikilink does not contain " +
                "the specified replacement target.",
                nameof(replacementTarget));
        }

        if (string.Equals(
                analysisResult.Occurrence.OriginalText,
                replacementText,
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "A redirect bypass change must modify " +
                "the original wikilink.",
                nameof(replacementText));
        }

        AnalysisResult = analysisResult;
        Resolution = analysisResult.Resolution;
        ReplacementText = replacementText;
        ReplacementTarget = replacementTarget;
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
    /// Gets the destination resolution associated with
    /// the bypassed redirect.
    /// </summary>
    public RedirectResolution Resolution { get; }

    #endregion

    #region Original content

    /// <summary>
    /// Gets the complete original wikilink markup.
    /// </summary>
    public string OriginalText =>
        Occurrence.OriginalText;

    /// <summary>
    /// Gets the original, unmodified target markup,
    /// including any leading colon, whitespace or
    /// section fragment.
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

    #region Replacement content

    /// <summary>
    /// Gets the complete replacement wikilink markup.
    /// </summary>
    public string ReplacementText { get; }

    /// <summary>
    /// Gets the actual replacement target markup,
    /// including any leading colon or section fragment.
    /// </summary>
    public string ReplacementTarget { get; }

    /// <summary>
    /// Gets the final resolved destination page title.
    /// </summary>
    /// <remarks>
    /// Does not include a leading colon or section fragment.
    /// </remarks>
    public string DestinationTitle =>
        Resolution.TargetTitle;

    /// <summary>
    /// Gets the destination section fragment supplied
    /// by the redirect resolution.
    /// </summary>
    /// <remarks>
    /// This is the fragment observed during API resolution,
    /// not necessarily the fragment used in the actual
    /// replacement wikilink.
    /// </remarks>
    public string RedirectSectionFragment =>
        Resolution.TargetFragment;

    /// <summary>
    /// Gets whether the actual replacement target
    /// contains a section fragment separator.
    /// </summary>
    public bool HasReplacementSectionFragment =>
        ReplacementTarget.Contains('#');

    /// <summary>
    /// Gets the section fragment used in the actual
    /// replacement target.
    /// </summary>
    public string ReplacementSectionFragment
    {
        get
        {
            int fragmentIndex =
                ReplacementTarget.IndexOf('#');

            return fragmentIndex >= 0
                ? ReplacementTarget[(fragmentIndex + 1)..]
                : string.Empty;
        }
    }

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

    /// <summary>
    /// Gets the length of the replacement wikilink markup.
    /// </summary>
    public int ReplacementLength =>
        ReplacementText.Length;

    /// <summary>
    /// Gets the difference in article text length resulting
    /// from this individual modification.
    /// </summary>
    /// <remarks>
    /// A positive value indicates an increase in length.
    /// A negative value indicates a decrease in length.
    /// </remarks>
    public int LengthDifference =>
        ReplacementLength - OriginalLength;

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
    /// Gets whether the redirect originally targeted
    /// a specific destination section.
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