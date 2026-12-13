using System;

namespace Twain.Core.API.Captcha;

/// <summary>
/// Resolves and validates image URLs supplied by
/// image-based CAPTCHA providers.
/// </summary>
public static class CaptchaImageUrlResolver
{
    /// <summary>
    /// Attempts to resolve a CAPTCHA image URL against
    /// the current wiki's API endpoint.
    /// </summary>
    public static bool TryResolve(
        string apiUrl,
        string imageUrl,
        out Uri? resolvedUri)
    {
        resolvedUri = null;

        if (string.IsNullOrWhiteSpace(apiUrl) ||
            string.IsNullOrWhiteSpace(imageUrl))
        {
            return false;
        }

        if (!Uri.TryCreate(
                apiUrl,
                UriKind.Absolute,
                out Uri? apiUri))
        {
            return false;
        }

        if (apiUri.Scheme != Uri.UriSchemeHttp &&
            apiUri.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        if (!Uri.TryCreate(
                apiUri,
                imageUrl,
                out Uri? imageUri))
        {
            return false;
        }

        if (!string.Equals(
                apiUri.Scheme,
                imageUri.Scheme,
                StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(
                apiUri.Host,
                imageUri.Host,
                StringComparison.OrdinalIgnoreCase) ||
            apiUri.Port != imageUri.Port ||
            !string.IsNullOrEmpty(imageUri.UserInfo) ||
            !string.IsNullOrEmpty(imageUri.Fragment))
        {
            return false;
        }

        resolvedUri = imageUri;

        return true;
    }
}