using System;
using System.Collections.Generic;
using System.Text.Json;

namespace Twain.Core.API.Capabilities;

/// <summary>
/// Parses API module capability information returned by
/// the MediaWiki paraminfo API.
/// </summary>
/// <remarks>
/// Missing or malformed module information is treated as
/// unavailable rather than as an empty capability snapshot.
/// </remarks>
public static class ApiModuleCapabilitiesParser
{
    /// <summary>
    /// Attempts to retrieve the advertised capabilities of
    /// a specific API module from a paraminfo response.
    /// </summary>
    /// <param name="responseJson">
    /// The JSON response returned by MediaWiki.
    /// </param>
    /// <param name="moduleName">
    /// The requested API module name or module path.
    /// </param>
    /// <param name="capabilities">
    /// The parsed capability snapshot, when available.
    /// </param>
    /// <returns>
    /// True when valid capability information was found;
    /// otherwise, false.
    /// </returns>
    public static bool TryParse(
        string? responseJson,
        string moduleName,
        out ApiModuleCapabilities? capabilities)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            moduleName);

        capabilities = null;

        if (string.IsNullOrWhiteSpace(responseJson))
        {
            return false;
        }

        try
        {
            using JsonDocument document =
                JsonDocument.Parse(
                    responseJson,
                    new JsonDocumentOptions
                    {
                        MaxDepth = 32
                    });

            JsonElement root =
                document.RootElement;

            if (root.ValueKind != JsonValueKind.Object ||
                root.TryGetProperty("error", out _) ||
                root.TryGetProperty("errors", out _))
            {
                return false;
            }

            if (!root.TryGetProperty(
                    "paraminfo",
                    out JsonElement paramInfo) ||
                paramInfo.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            if (!paramInfo.TryGetProperty(
                    "modules",
                    out JsonElement modules) ||
                modules.ValueKind != JsonValueKind.Array)
            {
                return false;
            }

            ApiModuleCapabilities? parsedCapabilities = null;

            foreach (JsonElement module in modules.EnumerateArray())
            {
                if (module.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                string? modulePath =
                    GetModulePath(module);

                if (!string.Equals(
                        modulePath,
                        moduleName,
                        StringComparison.Ordinal))
                {
                    continue;
                }

                // Reject ambiguous duplicate module definitions.
                if (parsedCapabilities is not null)
                {
                    return false;
                }

                if (!TryParseModule(
                        module,
                        moduleName,
                        out parsedCapabilities))
                {
                    return false;
                }
            }

            capabilities = parsedCapabilities;

            return capabilities is not null;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// Retrieves the full module path, falling back to
    /// the module name when no path is supplied.
    /// </summary>
    private static string? GetModulePath(
        JsonElement module)
    {
        if (module.TryGetProperty(
                "path",
                out JsonElement path))
        {
            return path.ValueKind == JsonValueKind.String
                ? path.GetString()
                : null;
        }

        if (module.TryGetProperty(
                "name",
                out JsonElement name) &&
            name.ValueKind == JsonValueKind.String)
        {
            return name.GetString();
        }

        return null;
    }

    /// <summary>
    /// Parses the parameter collection advertised by an
    /// individual API module.
    /// </summary>
    private static bool TryParseModule(
        JsonElement module,
        string moduleName,
        out ApiModuleCapabilities? capabilities)
    {
        capabilities = null;

        if (module.TryGetProperty("missing", out _))
        {
            return false;
        }

        if (!module.TryGetProperty(
                "parameters",
                out JsonElement parameters) ||
            parameters.ValueKind != JsonValueKind.Array)
        {
            return false;
        }

        List<string> parameterNames = new();

        foreach (JsonElement parameter in parameters.EnumerateArray())
        {
            if (parameter.ValueKind != JsonValueKind.Object ||
                !parameter.TryGetProperty(
                    "name",
                    out JsonElement name) ||
                name.ValueKind != JsonValueKind.String)
            {
                return false;
            }

            string? parameterName =
                name.GetString();

            if (string.IsNullOrWhiteSpace(parameterName))
            {
                return false;
            }

            parameterNames.Add(parameterName);
        }

        capabilities = new ApiModuleCapabilities(
            moduleName,
            parameterNames);

        return true;
    }
}