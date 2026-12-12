using System;

namespace Twain.Core.API.Captcha;

/// <summary>
/// Represents the outcome of a CAPTCHA verification
/// submission attempt.
/// </summary>
/// <remarks>
/// The result contains outcome information without retaining
/// submitted CAPTCHA answers, verification tokens, or
/// authentication credentials.
/// </remarks>
public sealed class CaptchaRetryResult
{
    private CaptchaRetryResult(
        CaptchaRetryStatus status,
        CaptchaContextValidationResult? validationResult = null,
        CaptchaChallenge replacementChallenge = null)
    {
        Status = status;
        ValidationResult = validationResult;
        ReplacementChallenge = replacementChallenge;
    }

    /// <summary>
    /// Gets the outcome of the verification submission attempt.
    /// </summary>
    public CaptchaRetryStatus Status { get; }

    /// <summary>
    /// Gets the context validation failure, when applicable.
    /// </summary>
    public CaptchaContextValidationResult? ValidationResult { get; }

    /// <summary>
    /// Gets the replacement CAPTCHA challenge returned by
    /// the server, when available.
    /// </summary>
    public CaptchaChallenge ReplacementChallenge { get; }

    /// <summary>
    /// Gets whether the pending edit was successfully saved.
    /// </summary>
    public bool IsSaved =>
        Status == CaptchaRetryStatus.Saved;

    /// <summary>
    /// Gets whether another CAPTCHA verification attempt
    /// is required.
    /// </summary>
    public bool RequiresVerification =>
        Status == CaptchaRetryStatus.VerificationRequired;

    /// <summary>
    /// Gets whether a replacement CAPTCHA challenge is available.
    /// </summary>
    public bool HasReplacementChallenge =>
        ReplacementChallenge is not null;

    /// <summary>
    /// Creates a result indicating that the edit was saved.
    /// </summary>
    public static CaptchaRetryResult Saved() =>
        new(CaptchaRetryStatus.Saved);

    /// <summary>
    /// Creates a result indicating that no pending edit exists.
    /// </summary>
    public static CaptchaRetryResult NoPendingEdit() =>
        new(CaptchaRetryStatus.NoPendingEdit);

    /// <summary>
    /// Creates a result indicating that another verification
    /// submission is already in progress.
    /// </summary>
    public static CaptchaRetryResult AlreadyInProgress() =>
        new(CaptchaRetryStatus.AlreadyInProgress);

    /// <summary>
    /// Creates a result indicating that the supplied response
    /// does not match the pending CAPTCHA challenge.
    /// </summary>
    public static CaptchaRetryResult ChallengeMismatch() =>
        new(CaptchaRetryStatus.ChallengeMismatch);

    /// <summary>
    /// Creates a result describing an invalid editing context.
    /// </summary>
    public static CaptchaRetryResult InvalidContext(
        CaptchaContextValidationResult validationResult)
    {
        if (!Enum.IsDefined(validationResult) ||
            validationResult == CaptchaContextValidationResult.Valid)
        {
            throw new ArgumentOutOfRangeException(
                nameof(validationResult),
                "A context validation failure is required.");
        }

        return new CaptchaRetryResult(
            CaptchaRetryStatus.InvalidContext,
            validationResult: validationResult);
    }

    /// <summary>
    /// Creates a result indicating that another CAPTCHA
    /// verification attempt is required.
    /// </summary>
    /// <param name="replacementChallenge">
    /// The replacement challenge returned by the server,
    /// if available.
    /// </param>
    public static CaptchaRetryResult VerificationRequired(
        CaptchaChallenge replacementChallenge = null) =>
        new(
            CaptchaRetryStatus.VerificationRequired,
            replacementChallenge: replacementChallenge);

    /// <summary>
    /// Creates a result indicating that submission was cancelled.
    /// </summary>
    public static CaptchaRetryResult Cancelled() =>
        new(CaptchaRetryStatus.Cancelled);

    /// <summary>
    /// Creates a result indicating that submission failed.
    /// </summary>
    public static CaptchaRetryResult Failed() =>
        new(CaptchaRetryStatus.Failed);
}