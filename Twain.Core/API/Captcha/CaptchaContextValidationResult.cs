namespace Twain.Core.API.Captcha;

/// <summary>
/// Identifies whether the original editing context remains
/// valid for a CAPTCHA verification attempt.
/// </summary>
public enum CaptchaContextValidationResult
{
    Valid = 0,

    WikiChanged,

    AuthenticationSessionChanged,

    UserNotAuthenticated,

    UserIdChanged,

    UserNameChanged,

    PageTitleChanged,

    PageIdChanged,

    RevisionIdChanged,

    BaseTimestampChanged,

    StartTimestampChanged,

    PageNotOpenForEditing,

    InsufficientPageMetadata
}