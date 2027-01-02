using Avalonia.Controls;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Twain.UI.Captcha.BrowserVerification;

/// <summary>
/// Coordinates the lifecycle of an individual browser-based
/// CAPTCHA verification operation.
/// </summary>
internal static class BrowserVerificationRunner
{
    /// <summary>
    /// Initializes the verification browser, processes incoming
    /// messages and waits for the verification response.
    /// </summary>
    /// <param name="webView">
    /// The browser control used for verification.
    /// </param>
    /// <param name="baseUri">
    /// The base URI used by the verification document.
    /// </param>
    /// <param name="buildVerificationHtml">
    /// Creates the verification document using the current
    /// verification identifier.
    /// </param>
    /// <param name="processBrowserMessage">
    /// Processes provider-specific browser messages.
    /// </param>
    /// <param name="initializationTimeout">
    /// The maximum time allowed for browser initialization.
    /// </param>
    /// <param name="timeProvider">
    /// The time provider used for initialization timing.
    /// </param>
    /// <param name="cancellationToken">
    /// The token used to cancel verification.
    /// </param>
    /// <returns>
    /// The verification response parameters.
    /// </returns>
    /// <remarks>
    /// This method must be called on the UI thread.
    /// Browser event subscriptions and navigation must remain
    /// on the UI thread throughout the verification operation.
    /// </remarks>
    internal static async Task<IReadOnlyDictionary<string, string>>
        RunAsync(
            NativeWebView webView,
            Uri baseUri,
            Func<string, string> buildVerificationHtml,
            Action<string, BrowserVerificationSession>
                processBrowserMessage,
            TimeSpan initializationTimeout,
            TimeProvider timeProvider,
            CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(webView);
        ArgumentNullException.ThrowIfNull(baseUri);
        ArgumentNullException.ThrowIfNull(buildVerificationHtml);
        ArgumentNullException.ThrowIfNull(processBrowserMessage);
        ArgumentNullException.ThrowIfNull(timeProvider);

        cancellationToken.ThrowIfCancellationRequested();

        BrowserVerificationSession session = new();

        void OnWebMessageReceived(
            object? sender,
            WebMessageReceivedEventArgs e)
        {
            if (!ReferenceEquals(sender, webView) ||
                session.IsCompleted ||
                cancellationToken.IsCancellationRequested ||
                string.IsNullOrWhiteSpace(e.Body))
            {
                return;
            }

            processBrowserMessage(e.Body, session);
        }

        using CancellationTokenRegistration registration =
            cancellationToken.Register(
                () => session.Completion.TrySetCanceled(
                    cancellationToken));

        webView.WebMessageReceived += OnWebMessageReceived;

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            string html = buildVerificationHtml(
                session.VerificationId);

            cancellationToken.ThrowIfCancellationRequested();

            webView.NavigateToString(html, baseUri);

            await BrowserVerificationInitialization
                .WaitForInitializationAsync(
                    session.InitializationCompletion.Task,
                    session.Completion.Task,
                    initializationTimeout,
                    timeProvider,
                    cancellationToken);

            return await session.Completion.Task;
        }
        finally
        {
            webView.WebMessageReceived -= OnWebMessageReceived;
        }
    }
}