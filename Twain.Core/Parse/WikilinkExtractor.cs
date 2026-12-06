using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;

namespace Twain.Core.Parse;

/// <summary>
/// Extracts individual wikilink occurrences from article
/// wikitext while preserving their original character positions.
/// </summary>
/// <remarks>
/// This component does not modify article content, resolve
/// redirects or perform API requests.
///
/// All returned positions refer to the original input text,
/// including occurrences contained within nested wikilinks.
/// </remarks>
public sealed class WikilinkExtractor
{
    #region Wiki classification

    private readonly Dictionary<string, int> NamespacePrefixes =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly HashSet<string> InterwikiPrefixes =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly bool HasCompletePrefixInformation;

    /// <summary>
    /// Initializes a wikilink extractor with optional wiki-specific
    /// namespace and interwiki classification information.
    /// </summary>
    /// <param name="namespacePrefixes">
    /// Known namespace names and aliases mapped to their
    /// corresponding namespace numbers.
    /// </param>
    /// <param name="interwikiPrefixes">
    /// Known interwiki prefixes for the current wiki.
    /// </param>
    /// <param name="hasCompletePrefixInformation">
    /// Whether the supplied namespace and interwiki information
    /// is complete enough to classify unrecognized prefixes
    /// as ordinary mainspace titles.
    /// </param>
    /// <remarks>
    /// Classification information is copied during construction
    /// so subsequent changes to the supplied collections do not
    /// affect an existing extractor.
    /// </remarks>
    public WikilinkExtractor(
        IEnumerable<KeyValuePair<string, int>>? namespacePrefixes = null,
        IEnumerable<string>? interwikiPrefixes = null,
        bool hasCompletePrefixInformation = false)
    {
        if (namespacePrefixes != null)
        {
            foreach (KeyValuePair<string, int> item in namespacePrefixes)
            {
                string prefix = NormalizePrefix(item.Key);

                if (string.IsNullOrEmpty(prefix))
                    continue;

                if (NamespacePrefixes.TryGetValue(
                        prefix, out int existingNamespace) &&
                    existingNamespace != item.Value)
                {
                    throw new ArgumentException(
                        $"Conflicting namespace mappings for '{prefix}'.",
                        nameof(namespacePrefixes));
                }

                NamespacePrefixes[prefix] = item.Value;
            }
        }

        if (interwikiPrefixes != null)
        {
            foreach (string item in interwikiPrefixes)
            {
                string prefix = NormalizePrefix(item);

                if (!string.IsNullOrEmpty(prefix))
                    InterwikiPrefixes.Add(prefix);
            }
        }

        HasCompletePrefixInformation = hasCompletePrefixInformation;
    }

    /// <summary>
    /// Initializes a wikilink extractor using an immutable
    /// wiki-specific metadata snapshot.
    /// </summary>
    /// <param name="metadata">
    /// Combined namespace and interwiki classification
    /// information for the current wiki.
    /// </param>
    /// <remarks>
    /// The supplied metadata must belong to the wiki whose
    /// article content is being examined.
    ///
    /// Classification remains conservative when complete
    /// prefix information is unavailable.
    ///
    /// The existing constructor is retained for callers
    /// supplying individual classification collections.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// The supplied metadata is null.
    /// </exception>
    public WikilinkExtractor(WikilinkMetadata metadata)
        : this(
            (metadata ?? throw new ArgumentNullException(
                nameof(metadata))).NamespacePrefixes,
            metadata.InterwikiPrefixes,
            metadata.HasCompletePrefixInformation)
    {
    }

    /// <summary>
    /// Normalizes a namespace or interwiki prefix using
    /// the shared wikilink metadata normalization rules.
    /// </summary>
    /// <remarks>
    /// This normalization applies only to prefix classification.
    /// It does not modify the original wikilink markup.
    /// </remarks>
    private static string NormalizePrefix(string prefix)
    {
        return WikilinkMetadata.NormalizePrefix(prefix);
    }

    #endregion
    /// <summary>
    /// Extracts wikilink occurrences from the supplied article text.
    /// </summary>
    /// <param name="articleText">
    /// The original article wikitext.
    /// </param>
    /// <param name="cancellationToken">
    /// Token used to cancel extraction.
    /// </param>
    /// <returns>
    /// A read-only collection of wikilink occurrences ordered
    /// by their original starting positions.
    /// </returns>
    public IReadOnlyList<WikilinkOccurrence> Extract(
        string articleText,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(articleText);

        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrEmpty(articleText))
            return Array.Empty<WikilinkOccurrence>();

        string searchableText = MaskProtectedContent(
            articleText,
            cancellationToken);

        List<WikilinkOccurrence> occurrences = new();

        ExtractOccurrences(
            articleText,
            searchableText,
            occurrences,
            cancellationToken);

        occurrences.Sort(
            (left, right) =>
                left.StartIndex.CompareTo(right.StartIndex));

        cancellationToken.ThrowIfCancellationRequested();

        return occurrences.AsReadOnly();
    }

    #region Protected content

    /// <summary>
    /// Identifies additional protected regions containing source
    /// code or other content that should not be interpreted as
    /// ordinary article wikilinks.
    /// </summary>
    private static readonly Regex AdditionalProtectedContent =
        new Regex(
            @"<(?<tag>source|syntaxhighlight|imagemap)\b[^>]*" +
            @"(?<!/)>.*?(?:</\k<tag>\s*>|\z)",
            RegexOptions.IgnoreCase |
            RegexOptions.Singleline |
            RegexOptions.Compiled);

    /// <summary>
    /// Masks protected content without changing the length
    /// or character positions of the original article.
    /// </summary>
    private static string MaskProtectedContent(
        string articleText,
        CancellationToken cancellationToken)
    {
        char[] characters = articleText.ToCharArray();

        MaskMatches(
            articleText,
            characters,
            WikiRegexes.UnformattedText,
            cancellationToken);

        MaskMatches(
            articleText,
            characters,
            WikiRegexes.Comments,
            cancellationToken);

        MaskMatches(
            new string(characters),
            characters,
            AdditionalProtectedContent,
            cancellationToken);

        return new string(characters);
    }

    /// <summary>
    /// Replaces matched content with spaces while preserving
    /// line endings and original character positions.
    /// </summary>
    private static void MaskMatches(
        string articleText,
        char[] characters,
        Regex expression,
        CancellationToken cancellationToken)
    {
        foreach (Match match in expression.Matches(articleText))
        {
            cancellationToken.ThrowIfCancellationRequested();

            int endIndex = match.Index + match.Length;

            for (int index = match.Index;
                 index < endIndex;
                 index++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (characters[index] != '\r' &&
                    characters[index] != '\n')
                {
                    characters[index] = ' ';
                }
            }
        }
    }

    #endregion

    #region Occurrence extraction

    /// <summary>
    /// Extracts top-level and nested wikilinks while retaining
    /// their positions within the original article.
    /// </summary>
    private void ExtractOccurrences(
            string articleText,
        string searchableText,
        List<WikilinkOccurrence> occurrences,
        CancellationToken cancellationToken)
    {
        Stack<ExtractionRegion> pendingRegions = new();

        pendingRegions.Push(
            new ExtractionRegion(
                0,
                searchableText.Length,
                0));

        while (pendingRegions.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            ExtractionRegion region = pendingRegions.Pop();

            string regionText = searchableText.Substring(
                region.StartIndex,
                region.Length);

            foreach (Match match in
                     WikiRegexes.SimpleWikiLink.Matches(regionText))
            {
                cancellationToken.ThrowIfCancellationRequested();

                int startIndex =
                    region.StartIndex + match.Index;

                int contentStartIndex = startIndex + 2;
                int contentLength = match.Length - 4;

                if (contentLength < 0)
                    continue;

                string searchableContent =
                    searchableText.Substring(
                        contentStartIndex,
                        contentLength);

                bool hasNestedLinks =
                    WikiRegexes.SimpleWikiLink.IsMatch(
                        searchableContent);

                WikilinkOccurrence occurrence =
                    CreateOccurrence(
                        articleText,
                        searchableContent,
                        startIndex,
                        match.Length,
                        region.NestingDepth,
                        hasNestedLinks,
                        cancellationToken);

                occurrences.Add(occurrence);

                if (hasNestedLinks)
                {
                    pendingRegions.Push(
                        new ExtractionRegion(
                            contentStartIndex,
                            contentLength,
                            region.NestingDepth + 1));
                }
            }
        }
    }

    /// <summary>
    /// Creates a structured occurrence from an extracted
    /// wikilink and its original article positions.
    /// </summary>
    private WikilinkOccurrence CreateOccurrence(
        string articleText,
        string searchableContent,
        int startIndex,
        int length,
        int nestingDepth,
        bool hasNestedLinks,
        CancellationToken cancellationToken)
    {
        string originalText =
            articleText.Substring(startIndex, length);

        string originalContent =
            originalText.Substring(2, length - 4);

        int pipeIndex = FindTopLevelPipe(
            searchableContent,
            cancellationToken);

        bool isPiped = pipeIndex >= 0;

        string originalTarget = isPiped
            ? originalContent[..pipeIndex]
            : originalContent;

        string displayText = isPiped
            ? originalContent[(pipeIndex + 1)..]
            : string.Empty;

        string targetTitle = originalTarget.TrimStart();

        bool hasLeadingColon =
            targetTitle.StartsWith(
                ":",
                StringComparison.Ordinal);

        if (hasLeadingColon)
            targetTitle = targetTitle[1..].TrimStart();

        int fragmentIndex = targetTitle.IndexOf('#');

        bool hasSectionFragment = fragmentIndex >= 0;

        string sectionFragment = hasSectionFragment
            ? targetTitle[(fragmentIndex + 1)..]
            : string.Empty;

        targetTitle = hasSectionFragment
            ? targetTitle[..fragmentIndex].Trim()
            : targetTitle.Trim();

        WikilinkKind linkKind = ClassifySyntax(
            targetTitle,
            hasSectionFragment);

        int? namespaceId = null;

        if (linkKind == WikilinkKind.Local)
        {
            namespaceId = Namespace.Mainspace;
        }
        else if (linkKind == WikilinkKind.Unknown)
        {
            (linkKind, namespaceId) =
                ClassifyPrefixedTarget(targetTitle);
        }

        return new WikilinkOccurrence
        {
            OriginalText = originalText,
            OriginalTarget = originalTarget,
            TargetTitle = targetTitle,
            SectionFragment = sectionFragment,
            DisplayText = displayText,

            StartIndex = startIndex,
            TargetStartIndex = startIndex + 2,

            IsPiped = isPiped,
            HasLeadingColon = hasLeadingColon,
            HasSectionFragment = hasSectionFragment,

            NestingDepth = nestingDepth,
            HasNestedLinks = hasNestedLinks,

            LinkKind = linkKind,
            NamespaceId = namespaceId
        };
    }

    #endregion

    #region Syntax handling

    /// <summary>
    /// Finds the first pipe separator that is not contained
    /// within a nested wikilink or template.
    /// </summary>
    /// <returns>
    /// The position of the separator, or -1 if none exists.
    /// </returns>
    private static int FindTopLevelPipe(
        string content,
        CancellationToken cancellationToken)
    {
        int linkDepth = 0;
        int templateDepth = 0;

        for (int index = 0;
             index < content.Length;
             index++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (index + 1 < content.Length)
            {
                char current = content[index];
                char next = content[index + 1];

                if (current == '[' && next == '[')
                {
                    linkDepth++;
                    index++;
                    continue;
                }

                if (current == ']' &&
                    next == ']' &&
                    linkDepth > 0)
                {
                    linkDepth--;
                    index++;
                    continue;
                }

                if (current == '{' && next == '{')
                {
                    templateDepth++;
                    index++;
                    continue;
                }

                if (current == '}' &&
                    next == '}' &&
                    templateDepth > 0)
                {
                    templateDepth--;
                    index++;
                    continue;
                }
            }

            if (content[index] == '|' &&
                linkDepth == 0 &&
                templateDepth == 0)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>
    /// Performs preliminary classification based on the
    /// extracted target syntax.
    /// </summary>
    /// <remarks>
    /// Namespace and interwiki prefixes require additional
    /// wiki-specific information and remain unclassified
    /// at this stage.
    /// </remarks>
    private static WikilinkKind ClassifySyntax(
        string targetTitle,
        bool hasSectionFragment)
    {
        if (string.IsNullOrWhiteSpace(targetTitle))
        {
            return hasSectionFragment
                ? WikilinkKind.LocalSection
                : WikilinkKind.Unsupported;
        }

        if (targetTitle.IndexOfAny(
            new[] { '[', ']', '{', '}', '|', '<', '>' }) >= 0)
        {
            return WikilinkKind.Unsupported;
        }

        if (targetTitle.StartsWith(
                "/",
                StringComparison.Ordinal) ||
            targetTitle.StartsWith(
                "../",
                StringComparison.Ordinal))
        {
            return WikilinkKind.Relative;
        }

        if (targetTitle.Contains(':'))
            return WikilinkKind.Unknown;

        return WikilinkKind.Local;
    }

    /// <summary>
    /// Classifies a target containing a potential namespace
    /// or interwiki prefix.
    /// </summary>
    /// <param name="targetTitle">
    /// The extracted target title without its leading colon
    /// or section fragment.
    /// </param>
    /// <returns>
    /// The destination classification and namespace number,
    /// when reliably determined.
    /// </returns>
    /// <remarks>
    /// Known local namespace prefixes take precedence over
    /// interwiki prefixes.
    ///
    /// Unrecognized prefixes remain unknown unless complete
    /// wiki-specific classification information is available.
    /// </remarks>
    private (WikilinkKind LinkKind, int? NamespaceId)
        ClassifyPrefixedTarget(string targetTitle)
    {
        int colonIndex = targetTitle.IndexOf(':');

        if (colonIndex <= 0)
            return (WikilinkKind.Unsupported, null);

        string prefix = NormalizePrefix(
            targetTitle[..colonIndex]);

        string remainingTitle =
            targetTitle[(colonIndex + 1)..].Trim();

        if (string.IsNullOrEmpty(prefix))
            return (WikilinkKind.Unsupported, null);

        if (NamespacePrefixes.TryGetValue(
                prefix, out int namespaceId))
        {
            if (string.IsNullOrEmpty(remainingTitle))
                return (WikilinkKind.Unsupported, null);

            return (WikilinkKind.Local, namespaceId);
        }

        if (InterwikiPrefixes.Contains(prefix))
        {
            return (WikilinkKind.Interwiki, null);
        }

        if (HasCompletePrefixInformation)
        {
            return (WikilinkKind.Local, Namespace.Mainspace);
        }

        return (WikilinkKind.Unknown, null);
    }

    #endregion

    #region Internal models

    /// <summary>
    /// Represents a region of the original article that
    /// remains to be examined for wikilink occurrences.
    /// </summary>
    private readonly record struct ExtractionRegion(
        int StartIndex,
        int Length,
        int NestingDepth);

    #endregion
}