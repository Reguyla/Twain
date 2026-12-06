using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml;

namespace Twain.Core.API;

/// <summary>
/// Parses namespace metadata from MediaWiki site-information
/// XML responses.
/// </summary>
/// <remarks>
/// This parser operates independently of network access,
/// application configuration, global namespace state and
/// user-interface components.
/// </remarks>
public static class SiteNamespaceParser
{
    /// <summary>
    /// Attempts to parse namespace names, canonical names
    /// and aliases from a MediaWiki query element.
    /// </summary>
    /// <param name="query">
    /// The MediaWiki query element containing site information.
    /// </param>
    /// <param name="metadata">
    /// The parsed namespace metadata when successful;
    /// otherwise, <see langword="null"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when namespace metadata was
    /// parsed successfully; otherwise, <see langword="false"/>.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// The supplied query element is null.
    /// </exception>
    /// <exception cref="FormatException">
    /// Namespace metadata contains malformed identifiers,
    /// conflicting definitions or invalid namespace names.
    /// </exception>
    public static bool TryParse(
        XmlElement query,
        out SiteNamespaceMetadata? metadata)
    {
        ArgumentNullException.ThrowIfNull(query);

        metadata = null;

        XmlElement? namespacesElement =
            query["namespaces"];

        XmlElement? aliasesElement =
            query["namespacealiases"];

        if (namespacesElement == null ||
            aliasesElement == null)
        {
            return false;
        }

        var namespaces =
            new Dictionary<int, string>();

        var canonicalNamespaces =
            new Dictionary<int, string>();

        var namespaceAliases =
            new Dictionary<int, List<string>>();

        ParseNamespaces(
            namespacesElement,
            namespaces,
            canonicalNamespaces);

        foreach (int namespaceId in namespaces.Keys)
        {
            namespaceAliases[namespaceId] =
                new List<string>();
        }

        ParseAliases(
            aliasesElement,
            namespaceAliases);

        metadata = new SiteNamespaceMetadata(
            namespaces,
            canonicalNamespaces,
            namespaceAliases);

        return true;
    }

    #region Namespace parsing

    /// <summary>
    /// Parses localized and canonical namespace names.
    /// </summary>
    private static void ParseNamespaces(
        XmlElement namespacesElement,
        Dictionary<int, string> namespaces,
        Dictionary<int, string> canonicalNamespaces)
    {
        foreach (XmlNode node in
                 namespacesElement.GetElementsByTagName("ns"))
        {
            if (node is not XmlElement element)
                continue;

            int namespaceId =
                ParseNamespaceId(element);

            // Mainspace does not have a namespace prefix.
            if (namespaceId == 0)
                continue;

            string namespaceName =
                element.InnerText;

            if (string.IsNullOrWhiteSpace(namespaceName))
            {
                throw new FormatException(
                    $"Namespace {namespaceId} has no name.");
            }

            AddNamespaceName(
                namespaces,
                namespaceId,
                namespaceName + ":");

            if (element.HasAttribute("canonical"))
            {
                string canonicalName =
                    element.GetAttribute("canonical");

                if (!string.IsNullOrWhiteSpace(
                        canonicalName))
                {
                    AddNamespaceName(
                        canonicalNamespaces,
                        namespaceId,
                        canonicalName + ":");
                }
            }
        }
    }

    /// <summary>
    /// Adds a namespace name while detecting conflicting
    /// definitions for the same namespace identifier.
    /// </summary>
    private static void AddNamespaceName(
        Dictionary<int, string> namespaces,
        int namespaceId,
        string namespaceName)
    {
        if (namespaces.TryGetValue(
                namespaceId,
                out string? existingName))
        {
            if (!string.Equals(
                    existingName,
                    namespaceName,
                    StringComparison.Ordinal))
            {
                throw new FormatException(
                    $"Conflicting names for namespace " +
                    $"{namespaceId}: '{existingName}' " +
                    $"and '{namespaceName}'.");
            }

            return;
        }

        namespaces.Add(
            namespaceId,
            namespaceName);
    }

    #endregion

    #region Alias parsing

    /// <summary>
    /// Parses aliases belonging to namespaces defined
    /// by the current site-information response.
    /// </summary>
    private static void ParseAliases(
        XmlElement aliasesElement,
        Dictionary<int, List<string>> namespaceAliases)
    {
        foreach (XmlNode node in
                 aliasesElement.GetElementsByTagName("ns"))
        {
            if (node is not XmlElement element)
                continue;

            int namespaceId =
                ParseNamespaceId(element);

            if (namespaceId == 0 ||
                !namespaceAliases.TryGetValue(
                    namespaceId,
                    out List<string>? aliases))
            {
                continue;
            }

            string alias =
                element.InnerText;

            if (!string.IsNullOrWhiteSpace(alias))
            {
                aliases.Add(alias);
            }
        }
    }

    #endregion

    #region Helpers

    /// <summary>
    /// Parses a namespace identifier using invariant culture.
    /// </summary>
    /// <exception cref="FormatException">
    /// The namespace identifier is missing or invalid.
    /// </exception>
    private static int ParseNamespaceId(
        XmlElement element)
    {
        string value =
            element.GetAttribute("id");

        if (!int.TryParse(
                value,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out int namespaceId))
        {
            throw new FormatException(
                $"Invalid namespace identifier: '{value}'.");
        }

        return namespaceId;
    }

    #endregion
}