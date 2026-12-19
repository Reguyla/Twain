using System.Text.Json;
using System.Text.Json.Nodes;

namespace Twain.Core.Configuration;

/// <summary>
/// Retrieves and caches the global wiki configuration used
/// by Twain's registration and compatibility workflows.
/// </summary>
/// <remarks>
/// The legacy AutoWikiBrowser global configuration remains
/// the configuration source until a dedicated Twain policy
/// and compatibility service is available.
///
/// This provider does not evaluate application versions,
/// check for application updates, determine user registration,
/// or display user interface notifications.
/// </remarks>
public sealed class GlobalWikiConfigurationProvider
{
    /// <summary>
    /// The legacy global configuration source.
    /// </summary>
    private const string DefaultConfigurationUrl =
        "https://en.wikipedia.org/w/index.php?" +
        "title=Wikipedia:AutoWikiBrowser/CheckPage/VersionJSON" +
        "&action=raw";

    private readonly Func<string, string> _downloadConfiguration;

    private readonly object _syncRoot = new();

    private string? _cachedConfiguration;

    /// <summary>
    /// Initializes a provider using the application's
    /// standard HTTP retrieval functionality.
    /// </summary>
    public GlobalWikiConfigurationProvider()
        : this(url => Tools.GetHTML(url))
    {
    }

    /// <summary>
    /// Initializes a provider using the specified
    /// configuration retrieval function.
    /// </summary>
    /// <param name="downloadConfiguration">
    /// Function responsible for retrieving the raw
    /// configuration text from the supplied URL.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// The supplied retrieval function is null.
    /// </exception>
    public GlobalWikiConfigurationProvider(
        Func<string, string> downloadConfiguration)
    {
        ArgumentNullException.ThrowIfNull(downloadConfiguration);

        _downloadConfiguration = downloadConfiguration;
    }

    /// <summary>
    /// Gets a value indicating whether valid global
    /// configuration has been retrieved and cached.
    /// </summary>
    public bool IsLoaded
    {
        get
        {
            lock (_syncRoot)
            {
                return _cachedConfiguration is not null;
            }
        }
    }

    /// <summary>
    /// Gets the cached raw global configuration text.
    /// </summary>
    /// <remarks>
    /// Returns null when valid configuration has not
    /// yet been successfully retrieved.
    /// </remarks>
    public string? CachedConfiguration
    {
        get
        {
            lock (_syncRoot)
            {
                return _cachedConfiguration;
            }
        }
    }

    /// <summary>
    /// Retrieves and parses the global wiki configuration.
    /// </summary>
    /// <param name="configuration">
    /// Contains the parsed configuration when successful;
    /// otherwise, null.
    /// </param>
    /// <returns>
    /// True when valid configuration is available;
    /// otherwise, false.
    /// </returns>
    /// <remarks>
    /// Successfully retrieved configuration is cached
    /// for subsequent requests.
    ///
    /// Failed retrieval attempts are not cached, allowing
    /// subsequent requests to retry.
    ///
    /// Each successful request returns an independent
    /// JSON object so callers cannot modify the cached
    /// configuration.
    /// </remarks>
    public bool TryLoadConfiguration(
        out JsonObject? configuration)
    {
        lock (_syncRoot)
        {
            configuration = null;

            try
            {
                string configurationText =
                    _cachedConfiguration ??
                    _downloadConfiguration(
                        DefaultConfigurationUrl);

                if (string.IsNullOrWhiteSpace(
                        configurationText))
                {
                    Tools.WriteDebug(
                        nameof(GlobalWikiConfigurationProvider),
                        "The global configuration returned no content.");

                    return false;
                }

                JsonNode? parsedConfiguration =
                    JsonNode.Parse(
                        configurationText,
                        documentOptions:
                            new JsonDocumentOptions
                            {
                                MaxDepth = 32
                            });

                if (parsedConfiguration is not JsonObject jsonObject)
                {
                    Tools.WriteDebug(
                        nameof(GlobalWikiConfigurationProvider),
                        "The global configuration did not contain a JSON object.");

                    return false;
                }

                if (!IsValidConfiguration(jsonObject))
                {
                    Tools.WriteDebug(
                        nameof(GlobalWikiConfigurationProvider),
                        "The global configuration contains missing or invalid policy properties.");

                    return false;
                }

                _cachedConfiguration = configurationText;

                configuration = jsonObject;

                return true;
            }
            catch (Exception ex)
                when (ex is JsonException
                    or IOException
                    or UnauthorizedAccessException
                    or System.Net.WebException
                    or HttpRequestException)
            {
                Tools.WriteDebug(
                    nameof(GlobalWikiConfigurationProvider),
                    "Unable to load global configuration: " +
                    ex.Message);

                return false;
            }
        }
    }

    /// <summary>
    /// Determines whether the global configuration contains
    /// the policy information required by Twain.
    /// </summary>
    /// <param name="configuration">
    /// The parsed global wiki configuration.
    /// </param>
    /// <returns>
    /// True when the required policy properties are present
    /// and structurally valid; otherwise, false.
    /// </returns>
    /// <remarks>
    /// Legacy AWB updater and version authorization properties
    /// are not required by Twain.
    ///
    /// Unknown properties are permitted to preserve compatibility
    /// with future configuration changes.
    /// </remarks>
    private static bool IsValidConfiguration(
        JsonObject configuration)
    {
        if (!IsValidStringArray(configuration["globalusers"]))
        {
            return false;
        }

        if (!IsValidStringArray(configuration["badnames"]))
        {
            return false;
        }

        if (configuration.ContainsKey("messages") &&
            configuration["messages"] is not JsonArray)
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Determines whether a JSON node is an array containing
    /// only non-empty string values.
    /// </summary>
    /// <param name="node">
    /// The JSON node to validate.
    /// </param>
    /// <returns>
    /// True when the node is a valid string array,
    /// including an empty array; otherwise, false.
    /// </returns>
    private static bool IsValidStringArray(JsonNode? node)
    {
        if (node is not JsonArray array)
        {
            return false;
        }

        foreach (JsonNode? item in array)
        {
            if (item is not JsonValue value ||
                !value.TryGetValue<string>(out string? text) ||
                string.IsNullOrWhiteSpace(text))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Clears the cached global configuration.
    /// </summary>
    /// <remarks>
    /// The next configuration request will retrieve
    /// fresh configuration from the remote source.
    /// </remarks>
    public void ClearCache()
    {
        lock (_syncRoot)
        {
            _cachedConfiguration = null;
        }
    }
}