using System;
using System.Collections.Generic;
using System.Xml;

namespace Twain.Core.API;

/// <summary>
/// Parses interwiki definitions from MediaWiki site-information
/// XML responses.
/// </summary>
/// <remarks>
/// This parser operates independently of network access,
/// global application configuration and user-interface
/// components.
/// </remarks>
public static class SiteInterwikiParser
{
    /// <summary>
    /// Attempts to parse interwiki metadata from a MediaWiki
    /// query element.
    /// </summary>
    /// <param name="query">
    /// The MediaWiki query element containing site information.
    /// </param>
    /// <param name="metadata">
    /// The parsed interwiki metadata when available;
    /// otherwise, <see langword="null"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when an interwiki map was
    /// present and parsed successfully; otherwise,
    /// <see langword="false"/>.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// The supplied query element is null.
    /// </exception>
    /// <exception cref="FormatException">
    /// An interwiki definition is malformed or conflicts
    /// with another definition for the same prefix.
    /// </exception>
    public static bool TryParse(
        XmlElement query,
        out SiteInterwikiMetadata? metadata)
    {
        ArgumentNullException.ThrowIfNull(query);

        metadata = null;

        XmlElement? interwikiElement =
            query["interwikimap"];

        if (interwikiElement == null)
        {
            return false;
        }

        var entries =
            new Dictionary<string, SiteInterwikiEntry>(
                StringComparer.OrdinalIgnoreCase);

        foreach (XmlNode node in interwikiElement.ChildNodes)
        {
            if (node is not XmlElement element)
                continue;

            if (element.Name != "iw")
            {
                throw new FormatException(
                    $"Unexpected interwiki element: " +
                    $"'{element.Name}'.");
            }

            SiteInterwikiEntry entry =
                ParseEntry(element);

            AddEntry(entries, entry);
        }

        metadata = new SiteInterwikiMetadata(
            entries.Values);

        return true;
    }

    #region Entry parsing

    /// <summary>
    /// Parses an individual MediaWiki interwiki definition.
    /// </summary>
    private static SiteInterwikiEntry ParseEntry(
        XmlElement element)
    {
        string prefix =
            element.GetAttribute("prefix");

        if (string.IsNullOrWhiteSpace(prefix))
        {
            throw new FormatException(
                "An interwiki definition has no prefix.");
        }

        if (prefix.Contains(':') ||
            !string.Equals(
                prefix,
                prefix.Trim(),
                StringComparison.Ordinal))
        {
            throw new FormatException(
                $"Invalid interwiki prefix: '{prefix}'.");
        }

        return new SiteInterwikiEntry
        {
            Prefix = prefix,

            Url =
                element.GetAttribute("url"),

            ApiUrl =
                element.GetAttribute("api"),

            Language =
                element.GetAttribute("language"),

            IsLocal =
                element.HasAttribute("local"),

            IsTranscludable =
                element.HasAttribute("trans")
        };
    }

    /// <summary>
    /// Adds an interwiki definition while detecting
    /// conflicting definitions for the same prefix.
    /// </summary>
    private static void AddEntry(
        Dictionary<string, SiteInterwikiEntry> entries,
        SiteInterwikiEntry entry)
    {
        if (entries.TryGetValue(
                entry.Prefix,
                out SiteInterwikiEntry? existing))
        {
            if (!AreEquivalent(existing, entry))
            {
                throw new FormatException(
                    $"Conflicting interwiki definitions " +
                    $"for prefix '{entry.Prefix}'.");
            }

            return;
        }

        entries.Add(entry.Prefix, entry);
    }

    /// <summary>
    /// Determines whether two definitions describe
    /// equivalent interwiki destinations.
    /// </summary>
    private static bool AreEquivalent(
        SiteInterwikiEntry first,
        SiteInterwikiEntry second)
    {
        return string.Equals(
                   first.Prefix,
                   second.Prefix,
                   StringComparison.OrdinalIgnoreCase) &&

               string.Equals(
                   first.Url,
                   second.Url,
                   StringComparison.Ordinal) &&

               string.Equals(
                   first.ApiUrl,
                   second.ApiUrl,
                   StringComparison.Ordinal) &&

               string.Equals(
                   first.Language,
                   second.Language,
                   StringComparison.Ordinal) &&

               first.IsLocal == second.IsLocal &&

               first.IsTranscludable ==
                   second.IsTranscludable;
    }

    #endregion
}