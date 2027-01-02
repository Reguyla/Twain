using System;
using System.Threading;
using System.Threading.Tasks;

namespace Twain.UI.Captcha.BrowserVerification;

/// <summary>
/// Provides shared initialization timeout and cancellation
/// handling for browser-based CAPTCHA verification providers.
/// </summary>
internal static class BrowserVerificationInitialization
{
    /// <summary>
    /// Waits for browser initialization or verification completion
    /// while enforcing the initialization timeout.
    /// </summary>
    /// <param name="initializationTask">
    /// The task representing browser initialization.
    /// </param>
    /// <param name="completionTask">
    /// The task representing verification completion.
    /// </param>
    /// <param name="initializationTimeout">
    /// The maximum time allowed for browser initialization.
    /// </param>
    /// <param name="timeProvider">
    /// The time provider used to measure the initialization timeout.
    /// </param>
    /// <param name="cancellationToken">
    /// The token used to cancel the verification operation.
    /// </param>
    /// <exception cref="TimeoutException">
    /// Browser initialization did not complete within
    /// the configured timeout.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// The verification operation was canceled.
    /// </exception>
    internal static async Task WaitForInitializationAsync(
        Task initializationTask,
        Task completionTask,
        TimeSpan initializationTimeout,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using CancellationTokenSource initializationCancellation =
            CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);

        Task initializationTimeoutTask = Task.Delay(
            initializationTimeout,
            timeProvider,
            initializationCancellation.Token);

        Task completedTask = await Task.WhenAny(
            initializationTask,
            completionTask,
            initializationTimeoutTask);

        initializationCancellation.Cancel();

        cancellationToken.ThrowIfCancellationRequested();

        if (completedTask == initializationTimeoutTask &&
            !initializationTask.IsCompleted &&
            !completionTask.IsCompleted)
        {
            throw new TimeoutException(
                "The CAPTCHA browser initialization timed out.");
        }
    }
}