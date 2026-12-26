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

        return new HCaptchaConfiguration(
            siteKey,
            StandardScriptUri);
    }
}