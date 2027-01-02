using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Twain.UI.Captcha.BrowserVerification;

/// <summary>
/// Maintains the state of an individual browser-based
/// CAPTCHA verification operation.
/// </summary>
internal sealed class BrowserVerificationSession
{
    /// <summary>
    /// Gets the unique identifier used to correlate browser
    /// messages with this verification operation.
    /// </summary>
    internal string VerificationId { get; } =
        Guid.NewGuid().ToString("N");

    /// <summary>
    /// Gets the completion source representing successful
    /// browser initialization.
    /// </summary>
    internal TaskCompletionSource<bool>
        InitializationCompletion
    { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// Gets the completion source representing the result
    /// of the verification operation.
    /// </summary>
    internal TaskCompletionSource<IReadOnlyDictionary<string, string>>
        Completion
    { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// Gets whether the verification operation has completed,
    /// failed or been canceled.
    /// </summary>
    internal bool IsCompleted =>
        Completion.Task.IsCompleted;

    /// <summary>
    /// Gets whether the browser has successfully initialized.
    /// </summary>
    internal bool IsInitialized =>
        InitializationCompletion.Task.IsCompletedSuccessfully;
}