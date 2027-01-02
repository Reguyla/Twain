using Avalonia.Controls;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Twain.Core.API.Captcha;

namespace Twain.UI.Captcha.BrowserVerification;

/// <summary>
/// Provides browser-based hCaptcha verification.
/// </summary>
public sealed class HCaptchaBrowserProvider : ICaptchaBrowserProvider
{

    public CaptchaProvider Provider =>
        CaptchaProvider.HCaptcha;

    private static readonly TimeSpan InitializationTimeout =
        TimeSpan.FromSeconds(30);

    /// <summary>
    /// Initializes the hCaptcha widget and collects its verification token.
    /// </summary>
    public async Task<IReadOnlyDictionary<string, string>>
        CollectResponseAsync(
            NativeWebView webView,
            CaptchaPendingEdit pendingEdit,
            CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(webView);
        ArgumentNullException.ThrowIfNull(pendingEdit);

        cancellationToken.ThrowIfCancellationRequested();

        HCaptchaConfiguration configuration =
            HCaptchaConfigurationResolver.Resolve(pendingEdit);

        Uri baseUri = ResolveBaseUri(pendingEdit.Context.ApiUrl);

        string verificationId = Guid.NewGuid().ToString("N");

        TaskCompletionSource<IReadOnlyDictionary<string, string>>
            completion = new(
                TaskCreationOptions.RunContinuationsAsynchronously);

        TaskCompletionSource<bool> initializationCompletion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        void OnWebMessageReceived(
            object? sender,
            WebMessageReceivedEventArgs e)
        {
            if (!ReferenceEquals(sender, webView) ||
                completion.Task.IsCompleted ||
                cancellationToken.IsCancellationRequested ||
                string.IsNullOrWhiteSpace(e.Body))
            {
                return;
            }

            ProcessBrowserMessage(
                e.Body,
                verificationId,
                pendingEdit.Challenge.Id,
                initializationCompletion,
                completion);
        }

        using CancellationTokenRegistration registration =
            cancellationToken.Register(
                () => completion.TrySetCanceled(cancellationToken));

        webView.WebMessageReceived += OnWebMessageReceived;

        try
        {
            string html = BuildVerificationHtml(
                configuration,
                verificationId);

            webView.NavigateToString(html, baseUri);

            await WaitForInitializationAsync(
                initializationCompletion.Task,
                completion.Task,
                InitializationTimeout,
                TimeProvider.System,
                cancellationToken);

            return await completion.Task;
        }
        finally
        {
            webView.WebMessageReceived -= OnWebMessageReceived;
        }
    }

    /// <summary>
    /// Parses and processes messages received from the
    /// hCaptcha verification browser.
    /// </summary>
    /// <param name="message">
    /// The JSON message received from the browser.
    /// </param>
    /// <param name="verificationId">
    /// The identifier of the current verification operation.
    /// </param>
    /// <param name="challengeId">
    /// The identifier of the pending CAPTCHA challenge.
    /// </param>
    /// <param name="initializationCompletion">
    /// The completion source for browser initialization.
    /// </param>
    /// <param name="completion">
    /// The completion source for the verification operation.
    /// </param>
    internal static void ProcessBrowserMessage(
            string message,
        string verificationId,
        string challengeId,
        TaskCompletionSource<bool> initializationCompletion,
        TaskCompletionSource<IReadOnlyDictionary<string, string>>
            completion)
    {
        try
        {
            using JsonDocument document =
                JsonDocument.Parse(message);

            JsonElement root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
                return;

            if (!root.TryGetProperty(
                    "verificationId",
                    out JsonElement verificationElement) ||
                verificationElement.ValueKind != JsonValueKind.String ||
                !string.Equals(
                    verificationElement.GetString(),
                    verificationId,
                    StringComparison.Ordinal))
            {
                return;
            }

            if (!root.TryGetProperty(
                    "type",
                    out JsonElement typeElement) ||
                typeElement.ValueKind != JsonValueKind.String)
            {
                return;
            }

            switch (typeElement.GetString())
            {
                case "initialized":

                    initializationCompletion.TrySetResult(true);

                    break;

                case "success":

                    ProcessVerificationToken(
                        root,
                        challengeId,
                        completion);

                    break;

                case "initialization-error":

                    completion.TrySetException(
                        new InvalidOperationException(
                            "Unable to load or initialize the hCaptcha widget."));

                    break;

                case "error":

                    completion.TrySetException(
                        new InvalidOperationException(
                            "hCaptcha verification encountered an error."));

                    break;

                case "expired":

                    completion.TrySetException(
                        new InvalidOperationException(
                            "The hCaptcha verification expired. Please try again."));

                    break;
            }
        }
        catch (JsonException)
        {
            // Ignore malformed browser messages.
        }
    }

    /// <summary>
    /// Extracts and validates the hCaptcha verification token
    /// and constructs the CAPTCHA response parameters.
    /// </summary>
    /// <param name="root">
    /// The browser verification message.
    /// </param>
    /// <param name="challengeId">
    /// The identifier of the pending CAPTCHA challenge.
    /// </param>
    /// <param name="completion">
    /// The completion source for the verification operation.
    /// </param>
    private static void ProcessVerificationToken(
        JsonElement root,
        string challengeId,
        TaskCompletionSource<IReadOnlyDictionary<string, string>>
            completion)
    {
        if (!root.TryGetProperty(
                "token",
                out JsonElement tokenElement) ||
            tokenElement.ValueKind != JsonValueKind.String)
        {
            return;
        }

        string? token = tokenElement.GetString();

        if (string.IsNullOrWhiteSpace(token))
        {
            completion.TrySetException(
                new InvalidOperationException(
                    "hCaptcha returned an empty verification token."));

            return;
        }

        completion.TrySetResult(
            new Dictionary<string, string>
            {
                ["captchaid"] = challengeId,
                ["captchaword"] = token
            });
    }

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
                "The hCaptcha browser initialization timed out.");
        }
    }

    /// <summary>
    /// Validates the wiki API URL and resolves the base URI
    /// used by the CAPTCHA verification browser.
    /// </summary>
    /// <param name="apiUrl">
    /// The API URL of the current wiki.
    /// </param>
    /// <returns>
    /// The base URI of the wiki.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The API URL is invalid or uses an unsupported scheme.
    /// </exception>
    private static Uri ResolveBaseUri(string apiUrl)
    {
        if (!Uri.TryCreate(
                apiUrl,
                UriKind.Absolute,
                out Uri? apiUri) ||
            (apiUri.Scheme != Uri.UriSchemeHttps &&
             apiUri.Scheme != Uri.UriSchemeHttp))
        {
            throw new InvalidOperationException(
                "The wiki API URL is invalid.");
        }

        return new UriBuilder(apiUri)
        {
            Path = "/",
            Query = string.Empty,
            Fragment = string.Empty
        }.Uri;
    }

    /// <summary>
    /// Builds the HTML and JavaScript document used to
    /// initialize and display the hCaptcha widget.
    /// </summary>
    /// <param name="configuration">
    /// The resolved hCaptcha configuration.
    /// </param>
    /// <param name="verificationId">
    /// The identifier used to correlate browser messages
    /// with the current verification operation.
    /// </param>
    /// <returns>
    /// The HTML document used by the verification browser.
    /// </returns>
    private static string BuildVerificationHtml(
        HCaptchaConfiguration configuration,
        string verificationId)
    {
        string encodedSiteKey =
            JsonSerializer.Serialize(configuration.SiteKey);

        string encodedScriptUri =
            JsonSerializer.Serialize(
                configuration.ScriptUri.AbsoluteUri);

        return $$"""
        <!DOCTYPE html>
        <html>
        <head>
            <meta charset="utf-8">
            <meta name="viewport"
                  content="width=device-width, initial-scale=1">

            <style>
                body {
                    font-family: sans-serif;
                    margin: 20px;
                    display: flex;
                    justify-content: center;
                    align-items: center;
                }
            </style>
        </head>
        <body>
            <div id="captcha"></div>

            <script>
                function invokeHost(message) {
                    if (typeof invokeCSharpAction === "function") {
                        message.verificationId = "{{verificationId}}";

                        invokeCSharpAction(JSON.stringify(message));
                    }
                }

                let initializationAttempts = 0;
                const maxInitializationAttempts = 40;
                const initializationInterval = 250;
                let initializationFailed = false;

                function reportInitializationFailure() {
                    if (initializationFailed) {
                        return;
                    }

                    initializationFailed = true;

                    invokeHost({
                        type: "initialization-error"
                    });
                }

                function initializeCaptcha() {
                    if (initializationFailed) {
                        return;
                    }

                    if (typeof hcaptcha === "undefined" ||
                        typeof hcaptcha.render !== "function") {

                        initializationAttempts++;

                        if (initializationAttempts >= maxInitializationAttempts) {
                            reportInitializationFailure();
                            return;
                        }

                        setTimeout(
                            initializeCaptcha,
                            initializationInterval);

                        return;
                    }

                    try {
                        hcaptcha.render("captcha", {
                            sitekey: {{encodedSiteKey}},

                            callback: function(token) {
                                invokeHost({
                                    type: "success",
                                    token: token
                                });
                            },

                            "error-callback": function() {
                                invokeHost({
                                    type: "error"
                                });
                            },

                            "expired-callback": function() {
                                invokeHost({
                                    type: "expired"
                                });
                            }
                        });

                        invokeHost({
                            type: "initialized"
                        });
                    }
                    catch {
                        reportInitializationFailure();
                    }
                }

                function loadCaptchaScript() {
                    const script = document.createElement("script");

                    script.src = {{encodedScriptUri}};
                    script.async = true;
                    script.onerror = reportInitializationFailure;

                    document.head.appendChild(script);

                    initializeCaptcha();
                }

                window.addEventListener(
                    "load",
                    loadCaptchaScript);
            </script>
        </body>
        </html>
        """;
    }
}
