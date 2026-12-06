using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Twain.Core.API;

/// <summary>
/// Represents an interwiki prefix defined by a MediaWiki site.
/// </summary>
/// <remarks>
/// Interwiki definitions describe destinations outside the
/// ordinary local namespace system. A local interwiki flag
/// does not necessarily indicate that the destination belongs
/// to the current wiki.
/// </remarks>
public sealed class SiteInterwikiEntry
{
    /// <summary>
    /// Gets the interwiki prefix.
    /// </summary>
    public string Prefix { get; init; } = string.Empty;

    /// <summary>
    /// Gets the destination URL template.
    /// </summary>
    public string Url { get; init; } = string.Empty;

    /// <summary>
    /// Gets the destination API URL, when supplied.
    /// </summary>
    public string ApiUrl { get; init; } = string.Empty;

    /// <summary>
    /// Gets the associated language name, when supplied.
    /// </summary>
    public string Language { get; init; } = string.Empty;

    /// <summary>
    /// Gets whether MediaWiki identifies this prefix
    /// as a local interwiki definition.
    /// </summary>
    public bool IsLocal { get; init; }

    /// <summary>
    /// Gets whether interwiki transclusion is permitted.
    /// </summary>
    public bool IsTranscludable { get; init; }

    /// <summary>
    /// Gets whether the destination URL is protocol-relative.
    /// </summary>
    public bool IsProtocolRelative =>
        Url.StartsWith("//", StringComparison.Ordinal);
}

/// <summary>
/// Represents an immutable snapshot of interwiki definitions
/// retrieved from a MediaWiki site.
/// </summary>
/// <remarks>
/// Prefix lookups are case-insensitive. The supplied collection
/// is copied during construction so subsequent modifications
/// cannot affect the metadata snapshot.
/// </remarks>
public sealed class SiteInterwikiMetadata
{
    /// <summary>
    /// Initializes a snapshot of the supplied interwiki entries.
    /// </summary>
    /// <param name="entries">
    /// Interwiki definitions supplied by the connected wiki.
    /// </param>
    public SiteInterwikiMetadata(
        IEnumerable<SiteInterwikiEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var definitions =
            new Dictionary<string, SiteInterwikiEntry>(
                StringComparer.OrdinalIgnoreCase);

        foreach (SiteInterwikiEntry entry in entries)
        {
            ArgumentNullException.ThrowIfNull(entry);

            if (string.IsNullOrWhiteSpace(entry.Prefix))
            {
                throw new ArgumentException(
                    "An interwiki prefix cannot be empty.",
                    nameof(entries));
            }

            definitions.Add(entry.Prefix, entry);
        }

        Entries =
            new ReadOnlyDictionary<string, SiteInterwikiEntry>(
                definitions);

        Prefixes =
            new List<string>(definitions.Keys).AsReadOnly();
    }

    /// <summary>
    /// Gets the interwiki definitions indexed by prefix.
    /// </summary>
    public IReadOnlyDictionary<string, SiteInterwikiEntry>
        Entries
    {
        get;
    }

    /// <summary>
    /// Gets the recognized interwiki prefixes.
    /// </summary>
    public IReadOnlyList<string> Prefixes
    {
        get;
    }

    /// <summary>
    /// Gets the number of interwiki definitions.
    /// </summary>
    public int Count => Entries.Count;

    /// <summary>
    /// Determines whether the specified interwiki prefix
    /// is defined by the wiki.
    /// </summary>
    /// <param name="prefix">
    /// The interwiki prefix to locate.
    /// </param>
    public bool ContainsPrefix(string prefix)
    {
        ArgumentNullException.ThrowIfNull(prefix);

        return Entries.ContainsKey(prefix);
    }

    /// <summary>
    /// Attempts to retrieve the definition associated with
    /// the specified interwiki prefix.
    /// </summary>
    public bool TryGetEntry(
        string prefix,
        out SiteInterwikiEntry? entry)
    {
        ArgumentNullException.ThrowIfNull(prefix);

        return Entries.TryGetValue(prefix, out entry);
    }
}