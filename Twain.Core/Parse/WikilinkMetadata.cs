using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Twain.Core.API;

namespace Twain.Core.Parse;

/// <summary>
/// Represents an immutable snapshot of wiki-specific
/// metadata used to classify wikilink targets.
/// </summary>
/// <remarks>
/// Combines localized namespace names, canonical namespace
/// names, namespace aliases and interwiki prefixes.
///
/// This component does not perform API requests or depend
/// on global application configuration.
///
/// Metadata belongs to a specific MediaWiki installation
/// and must not be reused for a different wiki.
/// </remarks>
public sealed class WikilinkMetadata
{
    #region Construction

    /// <summary>
    /// Initializes wikilink classification metadata for
    /// the specified MediaWiki installation.
    /// </summary>
    /// <param name="wikiUrl">
    /// The MediaWiki script URL identifying the wiki.
    /// </param>
    /// <param name="namespaceMetadata">
    /// Namespace definitions retrieved from the wiki,
    /// when available.
    /// </param>
    /// <param name="interwikiMetadata">
    /// Interwiki definitions retrieved from the wiki,
    /// when available.
    /// </param>
    /// <exception cref="ArgumentException">
    /// The wiki URL is invalid or conflicting namespace
    /// mappings are encountered.
    /// </exception>
    public WikilinkMetadata(
        string wikiUrl,
        SiteNamespaceMetadata? namespaceMetadata,
        SiteInterwikiMetadata? interwikiMetadata)
    {
        WikiUrl = NormalizeWikiUrl(wikiUrl);

        NamespaceMetadata = namespaceMetadata;

        InterwikiMetadata = interwikiMetadata;

        var namespacePrefixes =
            new Dictionary<string, int>(
                StringComparer.OrdinalIgnoreCase);

        var interwikiPrefixes =
            new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

        if (namespaceMetadata != null)
        {
            AddNamespaceNames(
                namespacePrefixes,
                namespaceMetadata.Namespaces);

            AddNamespaceNames(
                namespacePrefixes,
                namespaceMetadata.CanonicalNamespaces);

            AddNamespaceAliases(
                namespacePrefixes,
                namespaceMetadata.NamespaceAliases);
        }

        if (interwikiMetadata != null)
        {
            foreach (string prefix in
                     interwikiMetadata.Prefixes)
            {
                string normalized =
                    NormalizePrefix(prefix);

                if (!string.IsNullOrEmpty(normalized))
                {
                    interwikiPrefixes.Add(normalized);
                }
            }
        }

        NamespacePrefixes =
            new ReadOnlyDictionary<string, int>(
                namespacePrefixes);

        InterwikiPrefixes =
            new List<string>(
                interwikiPrefixes).AsReadOnly();

        InterwikiPrefixLookup = interwikiPrefixes;
    }

    #endregion

    #region Wiki identity

    /// <summary>
    /// Gets the normalized MediaWiki script URL
    /// associated with this metadata snapshot.
    /// </summary>
    public string WikiUrl { get; }

    /// <summary>
    /// Determines whether this snapshot belongs to
    /// the specified MediaWiki installation.
    /// </summary>
    /// <param name="wikiUrl">
    /// The MediaWiki script URL to compare.
    /// </param>
    public bool MatchesWiki(string wikiUrl)
    {
        return string.Equals(
            WikiUrl,
            NormalizeWikiUrl(wikiUrl),
            StringComparison.Ordinal);
    }

    /// <summary>
    /// Validates and normalizes a MediaWiki script URL.
    /// </summary>
    private static string NormalizeWikiUrl(
        string wikiUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            wikiUrl);

        if (!Uri.TryCreate(
                wikiUrl,
                UriKind.Absolute,
                out Uri? uri) ||

            (uri.Scheme != Uri.UriSchemeHttp &&
             uri.Scheme != Uri.UriSchemeHttps) ||

            !string.IsNullOrEmpty(uri.Query) ||

            !string.IsNullOrEmpty(uri.Fragment) ||

            !string.IsNullOrEmpty(uri.UserInfo))
        {
            throw new ArgumentException(
                "A valid MediaWiki script URL is required.",
                nameof(wikiUrl));
        }

        return uri.AbsoluteUri.TrimEnd('/') + "/";
    }

    #endregion

    #region Source metadata

    /// <summary>
    /// Gets the original immutable namespace metadata
    /// snapshot, when available.
    /// </summary>
    public SiteNamespaceMetadata? NamespaceMetadata
    {
        get;
    }

    /// <summary>
    /// Gets the original immutable interwiki metadata
    /// snapshot, when available.
    /// </summary>
    public SiteInterwikiMetadata? InterwikiMetadata
    {
        get;
    }

    /// <summary>
    /// Gets whether namespace metadata is available.
    /// </summary>
    public bool HasNamespaceMetadata =>
        NamespaceMetadata != null;

    /// <summary>
    /// Gets whether interwiki metadata is available.
    /// </summary>
    public bool HasInterwikiMetadata =>
        InterwikiMetadata != null;

    /// <summary>
    /// Gets whether both namespace and interwiki
    /// metadata snapshots are available.
    /// </summary>
    /// <remarks>
    /// Availability does not independently establish
    /// that the API returned complete information.
    /// </remarks>
    public bool HasCompleteMetadata =>
        HasNamespaceMetadata &&
        HasInterwikiMetadata;

    /// <summary>
    /// Gets whether the metadata is sufficiently complete
    /// to classify unrecognized prefixes as local titles.
    /// </summary>
    /// <remarks>
    /// Remains conservative until site-information
    /// completeness and mainspace aliases have been
    /// fully verified.
    /// </remarks>
    public bool HasCompletePrefixInformation => false;

    #endregion

    #region Prefix collections

    private readonly HashSet<string>
        InterwikiPrefixLookup;

    /// <summary>
    /// Gets normalized namespace names and aliases
    /// mapped to their namespace identifiers.
    /// </summary>
    public IReadOnlyDictionary<string, int>
        NamespacePrefixes
    {
        get;
    }

    /// <summary>
    /// Gets normalized interwiki prefixes.
    /// </summary>
    public IReadOnlyList<string> InterwikiPrefixes
    {
        get;
    }

    /// <summary>
    /// Gets the number of recognized namespace prefixes.
    /// </summary>
    public int NamespacePrefixCount =>
        NamespacePrefixes.Count;

    /// <summary>
    /// Gets the number of recognized interwiki prefixes.
    /// </summary>
    public int InterwikiPrefixCount =>
        InterwikiPrefixes.Count;

    /// <summary>
    /// Gets whether any namespace prefixes are available.
    /// </summary>
    public bool HasNamespacePrefixes =>
        NamespacePrefixCount > 0;

    /// <summary>
    /// Gets whether any interwiki prefixes are available.
    /// </summary>
    public bool HasInterwikiPrefixes =>
        InterwikiPrefixCount > 0;

    #endregion

    #region Prefix lookup

    /// <summary>
    /// Attempts to resolve a namespace name or alias
    /// to its namespace identifier.
    /// </summary>
    public bool TryGetNamespace(
        string prefix,
        out int namespaceId)
    {
        ArgumentNullException.ThrowIfNull(prefix);

        return NamespacePrefixes.TryGetValue(
            NormalizePrefix(prefix),
            out namespaceId);
    }

    /// <summary>
    /// Determines whether the supplied prefix represents
    /// a recognized namespace name or alias.
    /// </summary>
    public bool IsNamespacePrefix(string prefix)
    {
        return TryGetNamespace(prefix, out _);
    }

    /// <summary>
    /// Determines whether the supplied prefix represents
    /// a recognized interwiki definition.
    /// </summary>
    public bool IsInterwikiPrefix(string prefix)
    {
        ArgumentNullException.ThrowIfNull(prefix);

        return InterwikiPrefixLookup.Contains(
            NormalizePrefix(prefix));
    }

    /// <summary>
    /// Determines whether the supplied prefix appears
    /// in both namespace and interwiki definitions.
    /// </summary>
    public bool HasPrefixCollision(string prefix)
    {
        return IsNamespacePrefix(prefix) &&
               IsInterwikiPrefix(prefix);
    }

    #endregion

    #region Namespace collection construction

    /// <summary>
    /// Adds localized or canonical namespace names
    /// to the combined namespace prefix dictionary.
    /// </summary>
    private static void AddNamespaceNames(
        Dictionary<string, int> prefixes,
        IReadOnlyDictionary<int, string> names)
    {
        foreach (var entry in names)
        {
            AddNamespacePrefix(
                prefixes,
                entry.Value,
                entry.Key);
        }
    }

    /// <summary>
    /// Adds namespace aliases to the combined
    /// namespace prefix dictionary.
    /// </summary>
    private static void AddNamespaceAliases(
        Dictionary<string, int> prefixes,
        IReadOnlyDictionary<int,
            IReadOnlyList<string>> aliases)
    {
        foreach (var entry in aliases)
        {
            foreach (string alias in entry.Value)
            {
                AddNamespacePrefix(
                    prefixes,
                    alias,
                    entry.Key);
            }
        }
    }

    /// <summary>
    /// Adds a normalized namespace prefix while
    /// detecting conflicting namespace mappings.
    /// </summary>
    private static void AddNamespacePrefix(
        Dictionary<string, int> prefixes,
        string prefix,
        int namespaceId)
    {
        string normalized =
            NormalizePrefix(prefix);

        if (string.IsNullOrEmpty(normalized))
        {
            return;
        }

        if (prefixes.TryGetValue(
                normalized,
                out int existingNamespace) &&

            existingNamespace != namespaceId)
        {
            throw new ArgumentException(
                $"Conflicting namespace mappings for " +
                $"'{normalized}': {existingNamespace} " +
                $"and {namespaceId}.");
        }

        prefixes[normalized] = namespaceId;
    }

    #endregion

    #region Prefix normalization

    /// <summary>
    /// Normalizes a namespace or interwiki prefix
    /// for classification purposes.
    /// </summary>
    /// <remarks>
    /// This normalization does not modify article text.
    /// </remarks>
    internal static string NormalizePrefix(
        string prefix)
    {
        ArgumentNullException.ThrowIfNull(prefix);

        return prefix
            .Replace('_', ' ')
            .Trim()
            .TrimEnd(':')
            .Trim();
    }

    #endregion
}