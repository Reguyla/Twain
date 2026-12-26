using Twain.Core.API.Captcha;

namespace Twain.UI.Captcha.BrowserVerification;

/// <summary>
/// Resolves the configuration required for an
/// hCaptcha verification challenge.
/// </summary>
public static class HCaptchaConfigurationResolver
{
    private static readonly Uri StandardScriptUri =
        new("https://js.hcaptcha.com/1/api.js?render=explicit");

    /// <summary>
    /// Resolves the hCaptcha configuration from the
    /// supplied pending edit.
    /// </summary>
    public static HCaptchaConfiguration Resolve(
        CaptchaPendingEdit pendingEdit)
    {
        ArgumentNullException.ThrowIfNull(pendingEdit);

        CaptchaChallenge challenge = pendingEdit.Challenge;

        if (CaptchaProviderResolver.Resolve(challenge) !=
            CaptchaProvider.HCaptcha)
        {
            throw new InvalidOperationException(
                "The challenge is not an hCaptcha challenge.");
        }

        string siteKey = challenge.GetParameter("key");

        if (string.IsNullOrWhiteSpace(siteKey))
        {
            throw new InvalidOperationException(
                "The hCaptcha challenge does not contain a site key.");
        }

        if (string.IsNullOrWhiteSpace(challenge.Id))
        {
            throw new InvalidOperationException(
                "The hCaptcha challenge does not contain a challenge ID.");
        }

        if (IsWikimediaHost(pendingEdit.Context.ApiUrl))
        {
            throw new NotSupportedException(
                "Wikimedia hCaptcha verification requires a supported " +
                "privacy proxy and browser origin configuration.");
        }

        return new HCaptchaConfiguration(
            siteKey,
            StandardScriptUri);
    }

    /// <summary>
    /// Identifies known Wikimedia project and infrastructure domains.
    /// </summary>
    private static bool IsWikimediaHost(string apiUrl)
    {
        if (!Uri.TryCreate(
                apiUrl,
                UriKind.Absolute,
                out Uri? uri))
        {
            throw new InvalidOperationException(
                "The wiki API URL is invalid.");
        }

        string host = uri.IdnHost.TrimEnd('.');

        string[] domains =
        [
            "wikipedia.org",
        "wikimedia.org",
        "wikidata.org",
        "wiktionary.org",
        "wikibooks.org",
        "wikiquote.org",
        "wikisource.org",
        "wikinews.org",
        "wikiversity.org",
        "wikivoyage.org",
        "mediawiki.org",
        "wikifunctions.org",
        "wikimediafoundation.org",
        "wmflabs.org",
        "wmcloud.org"
        ];

        foreach (string domain in domains)
        {
            if (host.Equals(
                    domain,
                    StringComparison.OrdinalIgnoreCase) ||
                host.EndsWith(
                    "." + domain,
                    StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}