namespace Twain.Core.API.Captcha;

/// <summary>
/// Identifies the CAPTCHA provider associated with a challenge.
/// </summary>
public enum CaptchaProvider
{
    Unknown = 0,
    SimpleCaptcha,
    FancyCaptcha,
    QuestyCaptcha,
    HCaptcha,
    ReCaptcha,
    Turnstile
}

/// <summary>
/// Identifies CAPTCHA providers from MediaWiki challenge types.
/// </summary>
public static class CaptchaProviderResolver
{
    public static CaptchaProvider Resolve(
        CaptchaChallenge challenge)
    {
        ArgumentNullException.ThrowIfNull(challenge);

        return challenge.Type.Trim().ToLowerInvariant() switch
        {
            "simple" => CaptchaProvider.SimpleCaptcha,
            "question" => CaptchaProvider.QuestyCaptcha,
            "image" => CaptchaProvider.FancyCaptcha,

            "hcaptcha" => CaptchaProvider.HCaptcha,

            "recaptcha" or
            "recaptchanocaptcha" =>
                CaptchaProvider.ReCaptcha,

            "turnstile" => CaptchaProvider.Turnstile,

            _ => CaptchaProvider.Unknown
        };
    }
}