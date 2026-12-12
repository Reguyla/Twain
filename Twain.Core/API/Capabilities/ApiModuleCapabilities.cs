using System;
using System.Collections.Generic;

namespace Twain.Core.API.Capabilities;

/// <summary>
/// Represents an immutable snapshot of the parameters
/// advertised by a MediaWiki API module.
/// </summary>
/// <remarks>
/// Parameter availability describes the capabilities
/// advertised by the server and does not guarantee that
/// the current user has permission to execute the module.
/// </remarks>
public sealed class ApiModuleCapabilities
{
    private readonly HashSet<string> _parameters;

    /// <summary>
    /// Initializes a snapshot of an API module's
    /// advertised parameters.
    /// </summary>
    /// <param name="moduleName">
    /// The API module name or module path.
    /// </param>
    /// <param name="parameters">
    /// The parameter names advertised by the module.
    /// </param>
    public ApiModuleCapabilities(
        string moduleName,
        IEnumerable<string> parameters)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            moduleName);

        ArgumentNullException.ThrowIfNull(parameters);

        ModuleName = moduleName;

        _parameters = new HashSet<string>(
            StringComparer.Ordinal);

        foreach (string parameter in parameters)
        {
            if (string.IsNullOrWhiteSpace(parameter))
            {
                throw new ArgumentException(
                    "API parameter names cannot be empty.",
                    nameof(parameters));
            }

            _parameters.Add(parameter);
        }

        Parameters = new List<string>(
            _parameters).AsReadOnly();
    }

    /// <summary>
    /// Gets the API module name or module path.
    /// </summary>
    public string ModuleName { get; }

    /// <summary>
    /// Gets the parameter names advertised by the module.
    /// </summary>
    public IReadOnlyList<string> Parameters { get; }

    /// <summary>
    /// Determines whether the module advertises the
    /// specified API parameter.
    /// </summary>
    public bool SupportsParameter(string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            parameterName);

        return _parameters.Contains(parameterName);
    }
}