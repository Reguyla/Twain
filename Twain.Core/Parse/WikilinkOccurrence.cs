using System;

namespace Twain.Core.Parse;

/// <summary>
/// Identifies the type of destination referenced by a wikilink.
/// </summary>
public enum WikilinkKind
{
    /// <summary>
    /// The destination has not been reliably classified.
    /// </summary>
    Unknown,

    /// <summary>
    /// A link to a page on the current wiki.
    /// </summary>
    Local,

    /// <summary>
    /// A link to a section of the current page.
    /// </summary>
    LocalSection,

    /// <summary>
    /// A confirmed interwiki link.
    /// </summary>
    Interwiki,

    /// <summary>
    /// A relative page or subpage reference requiring
    /// the current article title for resolution.
    /// </summary>
    Relative,

    /// <summary>
    /// A wikilink containing invalid or unsupported syntax.
    /// </summary>
    Unsupported
}

/// <summary>
/// Represents an individual wikilink occurrence within the
/// original wikitext of an article.
/// </summary>
/// <remarks>
/// Preserves the original markup, target, display text,
/// section fragment and character positions.
///
/// This model does not resolve redirects, modify article text
/// or perform API requests.
///
/// All character positions are zero-based UTF-16 offsets
/// into the original article text.
/// </remarks>
public sealed class WikilinkOccurrence
{
    #region Original content

    /// <summary>
    /// Gets the complete original wikilink markup,
    /// including the opening and closing square brackets.
    /// </summary>
    public string OriginalText { get; init; } = string.Empty;

    /// <summary>
    /// Gets the original, unmodified target markup,
    /// including any leading colon, whitespace or section fragment.
    /// </summary>
    public string OriginalTarget { get; init; } = string.Empty;

    /// <summary>
    /// Gets the extracted page title without the leading
    /// colon or section fragment.
    /// </summary>
    /// <remarks>
    /// The title is not necessarily normalized or confirmed
    /// to exist by the MediaWiki API.
    /// </remarks>
    public string TargetTitle { get; init; } = string.Empty;

    /// <summary>
    /// Gets the original section fragment without the
    /// preceding hash separator.
    /// </summary>
    public string SectionFragment { get; init; } = string.Empty;

    /// <summary>
    /// Gets the original explicit display markup following
    /// the first applicable pipe separator.
    /// </summary>
    /// <remarks>
    /// For unpiped links, this property is empty.
    /// For file and category links, this may contain parameters
    /// or a sort key rather than visible display text.
    /// </remarks>
    public string DisplayText { get; init; } = string.Empty;

    #endregion

    #region Location information

    /// <summary>
    /// Gets the zero-based starting position of the complete
    /// wikilink within the original article text.
    /// </summary>
    public int StartIndex { get; init; }

    /// <summary>
    /// Gets the length of the complete original wikilink.
    /// </summary>
    public int Length => OriginalText.Length;

    /// <summary>
    /// Gets the exclusive ending position of the wikilink
    /// within the original article text.
    /// </summary>
    public int EndIndex => StartIndex + Length;

    /// <summary>
    /// Gets the zero-based starting position of the original
    /// target within the original article text.
    /// </summary>
    public int TargetStartIndex { get; init; }

    /// <summary>
    /// Gets the length of the original, unmodified target.
    /// </summary>
    public int TargetLength => OriginalTarget.Length;

    /// <summary>
    /// Gets the exclusive ending position of the original
    /// target within the original article text.
    /// </summary>
    public int TargetEndIndex => TargetStartIndex + TargetLength;

    #endregion

    #region Syntax information

    /// <summary>
    /// Gets whether the wikilink contains an explicit
    /// pipe separator.
    /// </summary>
    public bool IsPiped { get; init; }

    /// <summary>
    /// Gets whether the wikilink contains an explicit pipe
    /// separator with no following display markup.
    /// </summary>
    public bool HasEmptyPipe =>
        IsPiped && string.IsNullOrEmpty(DisplayText);

    /// <summary>
    /// Gets whether the original target contains an
    /// explicit leading colon.
    /// </summary>
    public bool HasLeadingColon { get; init; }

    /// <summary>
    /// Gets whether the original target contains a
    /// section fragment separator.
    /// </summary>
    /// <remarks>
    /// This property remains true when the section fragment
    /// itself is empty.
    /// </remarks>
    public bool HasSectionFragment { get; init; }

    /// <summary>
    /// Gets whether the wikilink contains a section
    /// fragment separator.
    /// </summary>
    public bool IsSectionLink => HasSectionFragment;

    /// <summary>
    /// Gets whether the wikilink references a section
    /// of the current article without specifying a page title.
    /// </summary>
    public bool IsLocalSectionLink =>
        HasSectionFragment &&
        string.IsNullOrWhiteSpace(TargetTitle);

    /// <summary>
    /// Gets the nesting depth of the wikilink.
    /// </summary>
    /// <remarks>
    /// A top-level wikilink has a depth of zero.
    /// A wikilink contained within another wikilink has
    /// a depth of one or greater.
    /// </remarks>
    public int NestingDepth { get; init; }

    /// <summary>
    /// Gets whether the wikilink is contained within
    /// another wikilink.
    /// </summary>
    public bool IsNested => NestingDepth > 0;

    /// <summary>
    /// Gets whether the wikilink contains one or more
    /// nested wikilinks.
    /// </summary>
    public bool HasNestedLinks { get; init; }

    #endregion

    #region Classification information

    /// <summary>
    /// Gets the classification of the wikilink destination.
    /// </summary>
    public WikilinkKind LinkKind { get; init; } =
        WikilinkKind.Unknown;

    /// <summary>
    /// Gets the namespace number of the target,
    /// when reliably determined.
    /// </summary>
    /// <remarks>
    /// A null value indicates that the namespace has not
    /// been determined or is not applicable.
    /// </remarks>
    public int? NamespaceId { get; init; }

    /// <summary>
    /// Gets whether the wikilink references a page
    /// on the current wiki.
    /// </summary>
    public bool IsLocal =>
        LinkKind == WikilinkKind.Local ||
        LinkKind == WikilinkKind.LocalSection;

    /// <summary>
    /// Gets whether the wikilink is a confirmed
    /// interwiki link.
    /// </summary>
    public bool IsInterwiki =>
        LinkKind == WikilinkKind.Interwiki;

    /// <summary>
    /// Gets whether the wikilink is a relative
    /// page or subpage reference.
    /// </summary>
    public bool IsRelative =>
        LinkKind == WikilinkKind.Relative;

    /// <summary>
    /// Gets whether the wikilink assigns the article
    /// to a category rather than linking to a category page.
    /// </summary>
    public bool IsCategoryMembership =>
        LinkKind == WikilinkKind.Local &&
        NamespaceId == Namespace.Category &&
        !HasLeadingColon;

    /// <summary>
    /// Gets whether the wikilink embeds a file rather
    /// than linking directly to its description page.
    /// </summary>
    public bool IsFileEmbedding =>
        LinkKind == WikilinkKind.Local &&
        NamespaceId == Namespace.File &&
        !HasLeadingColon;

    /// <summary>
    /// Gets whether the wikilink references a page
    /// in the Special namespace.
    /// </summary>
    public bool IsSpecialPage =>
        LinkKind == WikilinkKind.Local &&
        NamespaceId == Namespace.Special;

    /// <summary>
    /// Gets whether the wikilink references a page
    /// in the Media namespace.
    /// </summary>
    public bool IsMediaLink =>
        LinkKind == WikilinkKind.Local &&
        NamespaceId == Namespace.Media;

    #endregion
}