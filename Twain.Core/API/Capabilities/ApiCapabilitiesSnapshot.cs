using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Twain.Core.API.Capabilities;

/// <summary>
/// Represents an immutable snapshot of API capabilities
/// advertised by a specific MediaWiki endpoint.
/// </summary>
/// <remarks>
/// A missing module indicates that capability information
/// for that module is unavailable.
/// </remarks>
public sealed class ApiCapabilitiesSnapshot
{
    /// <summary>
    /// Initializes a wiki-specific API capability snapshot.
    /// </summary>
    /// <param name="apiUrl">
    /// The MediaWiki API endpoint.
    /// </param>
    /// <param name="modules">
    /// The successfully retrieved module capabilities.
    /// </param>
    public ApiCapabilitiesSnapshot(
        string apiUrl,
        IEnumerable<ApiModuleCapabilities> modules)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(apiUrl);
        ArgumentNullException.ThrowIfNull(modules);

        if (!Uri.TryCreate(
                apiUrl,
                UriKind.Absolute,
                out Uri? endpoint) ||
            (endpoint.Scheme != Uri.UriSchemeHttp &&
             endpoint.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException(
                "A valid HTTP or HTTPS API endpoint is required.",
                nameof(apiUrl));
        }

        ApiUrl = apiUrl;

        Dictionary<string, ApiModuleCapabilities> moduleMap =
            new(StringComparer.Ordinal);

        foreach (ApiModuleCapabilities module in modules)
        {
            if (module is null)
            {
                throw new ArgumentException(
                    "API module capabilities cannot be null.",
                    nameof(modules));
            }

            if (!moduleMap.TryAdd(
                    module.ModuleName,
                    module))
            {
                throw new ArgumentException(
                    "Duplicate API module capabilities are not allowed.",
                    nameof(modules));
            }
        }

        Modules =
            new ReadOnlyDictionary<string, ApiModuleCapabilities>(
                moduleMap);
    }

    /// <summary>
    /// Gets the MediaWiki API endpoint associated with
    /// this capability snapshot.
    /// </summary>
    public string ApiUrl { get; }

    /// <summary>
    /// Gets the successfully retrieved module capabilities.
    /// </summary>
    public IReadOnlyDictionary<string, ApiModuleCapabilities>
        Modules
    { get; }

    /// <summary>
    /// Gets whether any module capability information
    /// is available.
    /// </summary>
    public bool HasCapabilities =>
        Modules.Count > 0;

    /// <summary>
    /// Determines whether this snapshot belongs to
    /// the specified API endpoint.
    /// </summary>
    public bool MatchesEndpoint(string apiUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(apiUrl);

        return string.Equals(
            ApiUrl,
            apiUrl,
            StringComparison.Ordinal);
    }

    /// <summary>
    /// Attempts to retrieve the capability information
    /// for the specified API module.
    /// </summary>
    public bool TryGetModule(
        string moduleName,
        out ApiModuleCapabilities? capabilities)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            moduleName);

        return Modules.TryGetValue(
            moduleName,
            out capabilities);
    }
}