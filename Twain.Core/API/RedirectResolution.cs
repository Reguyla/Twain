using System;
using System.Collections.Generic;

namespace Twain.Core.API;

/// <summary>
/// Represents the destination status of a page title
/// returned by the MediaWiki API.
/// </summary>
public enum RedirectDestinationStatus
{
    /// <summary>
    /// The destination status could not be confirmed.
    /// </summary>
    Unconfirmed,

    /// <summary>
    /// The destination page exists.
    /// </summary>
    Exists,

    /// <summary>
    /// The destination page does not exist.
    /// </summary>
    Missing,

    /// <summary>
    /// The destination title is invalid.
    /// </summary>
    Invalid,

    /// <summary>
    /// The destination refers to an interwiki page.
    /// </summary>
    Interwiki
}

/// <summary>
/// Represents an individual redirect mapping returned
/// by the MediaWiki API.
/// </summary>
/// <param name="From">The source page title.</param>
/// <param name="To">The destination page title.</param>
/// <param name="Fragment">
/// The destination section fragment, if present.
/// </param>
public sealed record RedirectStep(
    string From,
    string To,
    string Fragment);

/// <summary>
/// Represents the result of resolving a page title through
/// the MediaWiki API.
///
/// Provides shared redirect information for article processing,
/// redirect bypassing, editor highlighting, article alerts,
/// and diagnostics.
/// </summary>
public sealed class RedirectResolution
{
    /// <summary>
    /// The original title submitted for resolution.
    /// </summary>
    public string OriginalTitle { get; init; } = string.Empty;

    /// <summary>
    /// The normalized title returned by the API.
    /// </summary>
    public string NormalizedTitle { get; init; } = string.Empty;

    /// <summary>
    /// The language-specific converted title returned by
    /// the API, when title conversion is applicable.
    /// </summary>
    public string ConvertedTitle { get; init; } = string.Empty;

    /// <summary>
    /// The final observed destination title after following
    /// the available redirect mappings.
    /// </summary>
    public string TargetTitle { get; init; } = string.Empty;

    /// <summary>
    /// The destination section, if the redirect targets
    /// a specific section of a page.
    /// </summary>
    public string TargetFragment { get; init; } = string.Empty;

    /// <summary>
    /// The namespace identifier of the source page,
    /// when confirmed by the API.
    /// </summary>
    public int? SourceNamespace { get; init; }

    /// <summary>
    /// The namespace identifier of the destination page,
    /// when confirmed by the API.
    /// </summary>
    public int? TargetNamespace { get; init; }

    /// <summary>
    /// The confirmed status of the destination page.
    /// </summary>
    public RedirectDestinationStatus DestinationStatus { get; init; }
        = RedirectDestinationStatus.Unconfirmed;

    /// <summary>
    /// The ordered redirect mappings observed during resolution.
    ///
    /// The MediaWiki API may omit intermediate or subsequent
    /// redirect steps, so this collection does not necessarily
    /// represent the complete redirect chain.
    /// </summary>
    public IReadOnlyList<RedirectStep> RedirectChain { get; init; }
        = Array.Empty<RedirectStep>();

    /// <summary>
    /// Indicates whether the observed redirect chain
    /// contains a cycle.
    /// </summary>
    public bool IsCircular { get; init; }

    /// <summary>
    /// Indicates whether conflicting section fragments were
    /// encountered while following the redirect chain.
    /// </summary>
    public bool HasAmbiguousFragment { get; init; }

    /// <summary>
    /// Indicates whether the available API response was
    /// insufficient to complete redirect resolution.
    /// </summary>
    public bool IsIncomplete { get; init; }

    /// <summary>
    /// Indicates whether the original title has an observed
    /// redirect mapping.
    /// </summary>
    public bool IsRedirect =>
        RedirectChain.Count > 0;

    /// <summary>
    /// The number of redirect steps observed during resolution.
    /// </summary>
    public int RedirectCount =>
        RedirectChain.Count;

    /// <summary>
    /// Indicates whether more than one redirect step
    /// was observed.
    /// </summary>
    public bool IsMultipleLevelRedirect =>
        RedirectCount > 1;

    /// <summary>
    /// Indicates whether the destination page has been
    /// confirmed to exist.
    /// </summary>
    public bool TargetExists =>
        DestinationStatus == RedirectDestinationStatus.Exists;

    /// <summary>
    /// Indicates whether the destination refers to
    /// an interwiki page.
    /// </summary>
    public bool IsInterwiki =>
        DestinationStatus == RedirectDestinationStatus.Interwiki;

    /// <summary>
    /// Indicates whether the redirect has a confirmed
    /// missing destination.
    ///
    /// Incomplete and circular redirect resolutions are
    /// excluded to prevent false broken redirect alerts.
    /// </summary>
    public bool IsBrokenRedirect =>
        IsRedirect &&
        !IsIncomplete &&
        !IsCircular &&
        DestinationStatus == RedirectDestinationStatus.Missing;

    /// <summary>
    /// Indicates whether the redirect targets a specific
    /// section of a destination page.
    /// </summary>
    public bool IsSectionRedirect =>
        IsRedirect &&
        !string.IsNullOrEmpty(TargetFragment);

    /// <summary>
    /// Indicates whether the redirect crosses namespace
    /// boundaries.
    ///
    /// Both namespace identifiers must be known before
    /// a cross-namespace redirect can be confirmed.
    /// </summary>
    public bool IsCrossNamespaceRedirect =>
        IsRedirect &&
        SourceNamespace.HasValue &&
        TargetNamespace.HasValue &&
        SourceNamespace != TargetNamespace;

    /// <summary>
    /// Indicates whether redirect resolution completed
    /// with a confirmed destination status.
    ///
    /// A resolved destination is not necessarily an existing
    /// page. Missing, invalid, and interwiki destinations
    /// may also have confirmed resolution results.
    /// </summary>
    public bool IsResolved =>
        !IsIncomplete &&
        !IsCircular &&
        !HasAmbiguousFragment &&
        DestinationStatus != RedirectDestinationStatus.Unconfirmed;

    /// <summary>
    /// Gets the complete observed destination, including
    /// the section fragment when one is present.
    /// </summary>
    public string FullTarget =>
        string.IsNullOrEmpty(TargetFragment)
            ? TargetTitle
            : $"{TargetTitle}#{TargetFragment}";

    /// <summary>
    /// Indicates whether this result represents a successfully
    /// resolved redirect with an existing destination that
    /// is preliminarily eligible for automatic bypassing.
    ///
    /// Additional article-level, namespace, wikilink context,
    /// and site-specific policy checks must be performed
    /// before modifying article content.
    /// </summary>
    public bool CanBypass =>
        IsResolved &&
        IsRedirect &&
        TargetExists &&
        !IsCrossNamespaceRedirect &&
        !string.IsNullOrWhiteSpace(TargetTitle);
}