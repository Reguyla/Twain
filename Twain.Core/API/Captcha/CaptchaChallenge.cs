using System.Collections.ObjectModel;

namespace Twain.Core.API.Captcha;

/// <summary>
/// Represents a CAPTCHA challenge returned by a MediaWiki API.
/// </summary>
/// <remarks>
/// Challenge information is independent of the API response format
/// and the user interface used to complete verification.
/// </remarks>
public sealed class CaptchaChallenge
{
    /// <summary>
    /// Gets the CAPTCHA type reported by the server.
    /// </summary>
    public string Type { get; }

    /// <summary>
    /// Gets the MIME type associated with the challenge.
    /// </summary>
    public string MimeType { get; }

    /// <summary>
    /// Gets the challenge identifier, when provided.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Gets the verification error reported by the server.
    /// </summary>
    public string Error { get; }

    /// <summary>
    /// Gets the original challenge parameters returned by the server.
    /// </summary>
    public IReadOnlyDictionary<string, string> Parameters { get; }

    public CaptchaChallenge(
        IReadOnlyDictionary<string, string> parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        Parameters =
            new ReadOnlyDictionary<string, string>(
                new Dictionary<string, string>(
                    parameters,
                    StringComparer.Ordinal));

        Type = GetParameter("type");
        MimeType = GetParameter("mime");
        Id = GetParameter("id");
        Error = GetParameter("error");
    }

    /// <summary>
    /// Gets a challenge parameter by name.
    /// </summary>
    public string GetParameter(string name)
    {
        return Parameters.TryGetValue(name, out string value)
            ? value
            : string.Empty;
    }
}
