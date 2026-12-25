namespace Twain.UI.Captcha.BrowserVerification;

/// <summary>
/// Defines the configuration required to initialize
/// an hCaptcha verification challenge.
/// </summary>
public sealed class HCaptchaConfiguration
{
    public HCaptchaConfiguration(
        string siteKey,
        Uri scriptUri)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(siteKey);
        ArgumentNullException.ThrowIfNull(scriptUri);

        if (!scriptUri.IsAbsoluteUri ||
            scriptUri.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(scriptUri.UserInfo))
        {
            throw new ArgumentException(
                "The hCaptcha script requires a valid HTTPS URI.",
                nameof(scriptUri));
        }

        SiteKey = siteKey;
        ScriptUri = scriptUri;
    }

    /// <summary>
    /// Gets the public site key used to initialize
    /// the hCaptcha widget.
    /// </summary>
    public string SiteKey { get; }

    /// <summary>
    /// Gets the approved JavaScript endpoint used
    /// to initialize hCaptcha.
    /// </summary>
    public Uri ScriptUri { get; }
}