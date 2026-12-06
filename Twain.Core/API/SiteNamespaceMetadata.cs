using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Twain.Core.API;

/// <summary>
/// Represents a read-only snapshot of namespace metadata
/// retrieved from a MediaWiki site.
/// </summary>
/// <remarks>
/// Namespace names, canonical names and aliases are supplied
/// by the connected wiki rather than inferred from global
/// application configuration.
///
/// All collections are copied during construction so changes
/// to the original collections cannot affect this snapshot.
/// </remarks>
public sealed class SiteNamespaceMetadata
{
    /// <summary>
    /// Initializes a snapshot of the supplied namespace metadata.
    /// </summary>
    /// <param name="namespaces">
    /// Localized namespace names indexed by namespace identifier.
    /// </param>
    /// <param name="canonicalNamespaces">
    /// API-provided canonical namespace names.
    /// </param>
    /// <param name="namespaceAliases">
    /// Namespace aliases indexed by namespace identifier.
    /// </param>
    public SiteNamespaceMetadata(
        IReadOnlyDictionary<int, string> namespaces,
        IReadOnlyDictionary<int, string> canonicalNamespaces,
        IReadOnlyDictionary<int, List<string>> namespaceAliases)
    {
        ArgumentNullException.ThrowIfNull(namespaces);
        ArgumentNullException.ThrowIfNull(canonicalNamespaces);
        ArgumentNullException.ThrowIfNull(namespaceAliases);

        Namespaces =
            new ReadOnlyDictionary<int, string>(
                new Dictionary<int, string>(namespaces));

        CanonicalNamespaces =
            new ReadOnlyDictionary<int, string>(
                new Dictionary<int, string>(
                    canonicalNamespaces));

        var aliases =
            new Dictionary<int, IReadOnlyList<string>>();

        foreach (var entry in namespaceAliases)
        {
            aliases[entry.Key] =
                new List<string>(entry.Value).AsReadOnly();
        }

        NamespaceAliases =
            new ReadOnlyDictionary<int, IReadOnlyList<string>>(
                aliases);
    }

    /// <summary>
    /// Gets localized namespace names indexed by identifier.
    /// </summary>
    /// <remarks>
    /// Mainspace is excluded. Namespace names include their
    /// trailing colon for compatibility with existing consumers.
    /// </remarks>
    public IReadOnlyDictionary<int, string> Namespaces
    {
        get;
    }

    /// <summary>
    /// Gets canonical namespace names supplied by MediaWiki.
    /// </summary>
    /// <remarks>
    /// Only canonical names explicitly supplied by the API
    /// are included. Missing names are not inferred from
    /// English Wikipedia or other wiki configurations.
    /// </remarks>
    public IReadOnlyDictionary<int, string> CanonicalNamespaces
    {
        get;
    }

    /// <summary>
    /// Gets the read-only namespace alias collections.
    /// </summary>
    public IReadOnlyDictionary<int, IReadOnlyList<string>>
        NamespaceAliases
    {
        get;
    }

    /// <summary>
    /// Gets the number of non-mainspace namespaces.
    /// </summary>
    public int NamespaceCount => Namespaces.Count;

    /// <summary>
    /// Gets the number of explicitly supplied canonical names.
    /// </summary>
    public int CanonicalNamespaceCount =>
        CanonicalNamespaces.Count;

    /// <summary>
    /// Gets the total number of namespace aliases.
    /// </summary>
    public int NamespaceAliasCount
    {
        get
        {
            int count = 0;

            foreach (var aliases in NamespaceAliases.Values)
            {
                count += aliases.Count;
            }

            return count;
        }
    }

    /// <summary>
    /// Determines whether the specified namespace exists.
    /// </summary>
    /// <param name="namespaceId">
    /// The namespace identifier.
    /// </param>
    public bool ContainsNamespace(int namespaceId)
    {
        return Namespaces.ContainsKey(namespaceId);
    }
}