using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Twain.Core.API.Captcha;

/// <summary>
/// Represents verification information supplied in response
/// to a CAPTCHA challenge.
/// </summary>
/// <remarks>
/// Response parameters may contain sensitive verification
/// answers or tokens and must not be persisted or logged.
///
/// A response does not indicate that verification has
/// succeeded. Verification is performed by the wiki when
/// the associated API request is submitted.
/// </remarks>
public sealed class CaptchaResponse
{
    /// <summary>
    /// Creates an immutable CAPTCHA response associated
    /// with the supplied challenge.
    /// </summary>
    /// <param name="challenge">
    /// The challenge for which verification was performed.
    /// </param>
    /// <param name="parameters">
    /// The verification parameters to submit to the wiki.
    /// </param>
    public CaptchaResponse(
        CaptchaChallenge challenge,
        IReadOnlyDictionary<string, string> parameters)
    {
        ArgumentNullException.ThrowIfNull(challenge);
        ArgumentNullException.ThrowIfNull(parameters);

        if (parameters.Count == 0)
        {
            throw new ArgumentException(
                "CAPTCHA response parameters are required.",
                nameof(parameters));
        }

        Dictionary<string, string> responseParameters =
            new(StringComparer.Ordinal);

        foreach (KeyValuePair<string, string> parameter
            in parameters)
        {
            if (string.IsNullOrWhiteSpace(parameter.Key))
            {
                throw new ArgumentException(
                    "CAPTCHA parameter names cannot be empty.",
                    nameof(parameters));
            }

            if (parameter.Value is null)
            {
                throw new ArgumentException(
                    "CAPTCHA parameter values cannot be null.",
                    nameof(parameters));
            }

            if (!IsSupportedParameter(parameter.Key))
            {
                throw new ArgumentException(
                    "Unsupported CAPTCHA response parameter.",
                    nameof(parameters));
            }

            responseParameters.Add(
                parameter.Key,
                parameter.Value);
        }

        Challenge = challenge;

        Parameters =
            new ReadOnlyDictionary<string, string>(
                responseParameters);
    }

    /// <summary>
    /// Gets the challenge associated with this response.
    /// </summary>
    public CaptchaChallenge Challenge { get; }

    /// <summary>
    /// Gets the verification parameters required for
    /// submission to the wiki.
    /// </summary>
    /// <remarks>
    /// These values may contain sensitive verification data.
    /// </remarks>
    public IReadOnlyDictionary<string, string> Parameters
    {
        get;
    }

    /// <summary>
    /// Determines whether the supplied parameter is an
    /// explicitly supported CAPTCHA verification parameter.
    /// </summary>
    private static bool IsSupportedParameter(
        string parameterName)
    {
        return parameterName is
            "captchaid" or
            "captchaword" or
            "wgConfirmEditForceShowCaptcha" or
            "h-captcha-response";
    }

    /// <summary>
    /// Returns a safe description without exposing
    /// verification answers or tokens.
    /// </summary>
    public override string ToString()
    {
        return "CAPTCHA response";
    }
}