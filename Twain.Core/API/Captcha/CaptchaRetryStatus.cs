namespace Twain.Core.API.Captcha;

/// <summary>
/// Identifies the outcome of an attempt to submit a pending
/// edit with CAPTCHA verification.
/// </summary>
public enum CaptchaRetryStatus
{
    /// <summary>
    /// The edit was successfully saved.
    /// </summary>
    Saved = 0,

    /// <summary>
    /// No pending CAPTCHA edit is available.
    /// </summary>
    NoPendingEdit,

    /// <summary>
    /// A CAPTCHA verification submission is already in progress.
    /// </summary>
    AlreadyInProgress,

    /// <summary>
    /// The verification response does not correspond to the
    /// current pending CAPTCHA challenge.
    /// </summary>
    ChallengeMismatch,

    /// <summary>
    /// The original editing context is no longer valid.
    /// </summary>
    InvalidContext,

    /// <summary>
    /// The server requires another CAPTCHA verification attempt.
    /// </summary>
    VerificationRequired,

    /// <summary>
    /// The verification submission was cancelled.
    /// </summary>
    Cancelled,

    /// <summary>
    /// The edit could not be saved because of another failure.
    /// </summary>
    Failed
}