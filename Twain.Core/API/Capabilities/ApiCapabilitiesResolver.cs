using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Twain.Core.API.Capabilities;

/// <summary>
/// Discovers API module capabilities advertised by a MediaWiki endpoint.
/// </summary>
/// <remarks>
/// Capability discovery identifies advertised API parameters rather
/// than assuming their availability based on the MediaWiki version.
///
/// Discovery does not establish whether the current user has permission
/// to perform an operation.
/// </remarks>
public sealed class ApiCapabilitiesResolver
{
    private readonly AsyncApiEditModern _editor;

    /// <summary>
    /// Creates a capability resolver using an existing API editor.
    /// </summary>
    /// <param name="editor">
    /// The editor used to retrieve API capability information.
    /// </param>
    public ApiCapabilitiesResolver(AsyncApiEditModern editor)
    {
        ArgumentNullException.ThrowIfNull(editor);

        _editor = editor;
    }

    /// <summary>
    /// Retrieves the capabilities advertised by the requested API modules.
    /// </summary>
    /// <param name="moduleNames">
    /// The API module names or paths to inspect.
    /// </param>
    /// <param name="cancellationToken">
    /// Token used to cancel capability discovery.
    /// </param>
    /// <returns>
    /// A snapshot containing the successfully discovered module capabilities.
    /// </returns>
    /// <remarks>
    /// Modules that cannot be parsed are omitted from the snapshot.
    /// An omitted module must not be interpreted as confirmation that
    /// its parameters are unsupported.
    ///
    /// Transport failures and cancellation are propagated to the caller.
    /// </remarks>
    public async Task<ApiCapabilitiesSnapshot> ResolveAsync(
        IEnumerable<string> moduleNames,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(moduleNames);

        List<string> requestedModules =
            PrepareModuleNames(moduleNames);

        cancellationToken.ThrowIfCancellationRequested();

        string apiUrl = _editor.ApiURL;

        if (requestedModules.Count == 0)
        {
            return new ApiCapabilitiesSnapshot(
                apiUrl,
                Array.Empty<ApiModuleCapabilities>());
        }

        string requestUrl = BuildRequestUrl(
            apiUrl,
            requestedModules);

        string response = await _editor.HttpGetAsync(
            requestUrl,
            cancellationToken).ConfigureAwait(false);

        cancellationToken.ThrowIfCancellationRequested();

        List<ApiModuleCapabilities> discoveredModules = new();

        foreach (string moduleName in requestedModules)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (ApiModuleCapabilitiesParser.TryParse(
                    response,
                    moduleName,
                    out ApiModuleCapabilities? capabilities) &&
                capabilities is not null)
            {
                discoveredModules.Add(capabilities);
            }
        }

        return new ApiCapabilitiesSnapshot(
            apiUrl,
            discoveredModules);
    }

    /// <summary>
    /// Retrieves capabilities relevant to submitting article edits.
    /// </summary>
    /// <param name="cancellationToken">
    /// Token used to cancel capability discovery.
    /// </param>
    /// <returns>
    /// A snapshot containing available main and edit module capabilities.
    /// </returns>
    public Task<ApiCapabilitiesSnapshot> ResolveEditCapabilitiesAsync(
        CancellationToken cancellationToken = default)
    {
        return ResolveAsync(
            new[] { "main", "edit" },
            cancellationToken);
    }

    /// <summary>
    /// Validates requested module names and removes duplicate entries.
    /// </summary>
    private static List<string> PrepareModuleNames(
        IEnumerable<string> moduleNames)
    {
        List<string> requestedModules = new();

        HashSet<string> uniqueModules =
            new(StringComparer.Ordinal);

        foreach (string moduleName in moduleNames)
        {
            if (string.IsNullOrWhiteSpace(moduleName))
            {
                throw new ArgumentException(
                    "API module names cannot be empty.",
                    nameof(moduleNames));
            }

            if (moduleName.Contains('|'))
            {
                throw new ArgumentException(
                    "API module names cannot contain module separators.",
                    nameof(moduleNames));
            }

            if (uniqueModules.Add(moduleName))
            {
                requestedModules.Add(moduleName);
            }
        }

        return requestedModules;
    }

    /// <summary>
    /// Constructs a parameter information request for the specified modules.
    /// </summary>
    private static string BuildRequestUrl(
        string apiUrl,
        IReadOnlyCollection<string> moduleNames)
    {
        string modules = Uri.EscapeDataString(
            string.Join("|", moduleNames));

        UriBuilder builder = new(apiUrl)
        {
            Query =
                "action=paraminfo" +
                "&format=json" +
                "&modules=" + modules,

            Fragment = string.Empty
        };

        return builder.Uri.AbsoluteUri;
    }
}