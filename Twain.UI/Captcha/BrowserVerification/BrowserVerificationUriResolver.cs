using System;

namespace Twain.UI.Captcha.BrowserVerification;

/// <summary>
/// Provides shared URI resolution for browser-based
/// CAPTCHA verification providers.
/// </summary>
internal static class BrowserVerificationUriResolver
{
    /// <summary>
    /// Validates the wiki API URL and resolves the base URI
    /// used by the CAPTCHA verification browser.
    /// </summary>
    /// <param name="apiUrl">
    /// The API URL of the current wiki.
    /// </param>
    /// <returns>
    /// The base URI of the wiki.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The API URL is invalid or uses an unsupported scheme.
    /// </exception>
    internal static Uri ResolveBaseUri(string apiUrl)
    {
        if (!Uri.TryCreate(
                apiUrl,
                UriKind.Absolute,
                out Uri? apiUri) ||
            (apiUri.Scheme != Uri.UriSchemeHttps &&
             apiUri.Scheme != Uri.UriSchemeHttp))
        {
            throw new InvalidOperationException(
                "The wiki API URL is invalid.");
        }

        return new UriBuilder(apiUri)
        {
            Path = "/",
            Query = string.Empty,
            Fragment = string.Empty
        }.Uri;
    }
}