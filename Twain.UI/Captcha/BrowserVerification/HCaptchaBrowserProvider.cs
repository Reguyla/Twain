using Avalonia.Controls;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Encodings.Web;
using Twain.Core.API.Captcha;

namespace Twain.UI.Captcha.BrowserVerification;

/// <summary>
/// Provides browser-based hCaptcha verification.
/// </summary>
public sealed class HCaptchaBrowserProvider : ICaptchaBrowserProvider
{
    private const string HCaptchaScriptUrl =
        "https://js.hcaptcha.com/1/api.js?render=explicit";

    public CaptchaProvider Provider =>
        CaptchaProvider.HCaptcha;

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

        string siteKey =
            pendingEdit.Challenge.GetParameter("key");

        if (string.IsNullOrWhiteSpace(siteKey))
        {
            throw new InvalidOperationException(
                "The hCaptcha challenge does not contain a site key.");
        }

        if (!Uri.TryCreate(
                pendingEdit.Context.ApiUrl,
                UriKind.Absolute,
                out Uri? apiUri) ||
            (apiUri.Scheme != Uri.UriSchemeHttps &&
             apiUri.Scheme != Uri.UriSchemeHttp))
        {
            throw new InvalidOperationException(
                "The wiki API URL is invalid.");
        }

        Uri baseUri = new UriBuilder(apiUri)
        {
            Path = "/",
            Query = string.Empty,
            Fragment = string.Empty
        }.Uri;

        string encodedSiteKey =
            HtmlEncoder.Default.Encode(siteKey);

        TaskCompletionSource<IReadOnlyDictionary<string, string>>
            completion = new(
                TaskCreationOptions.RunContinuationsAsynchronously);

        void OnWebMessageReceived(
            object? sender,
            WebMessageReceivedEventArgs e)
        {
            if (!ReferenceEquals(sender, webView))
                return;

            try
            {
                using JsonDocument document =
                    JsonDocument.Parse(e.Body);

                JsonElement root = document.RootElement;

                string type =
                    root.GetProperty("type").GetString() ?? string.Empty;

                if (type == "success")
                {
                    string token =
                        root.GetProperty("token").GetString()
                        ?? string.Empty;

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
                            ["captchaid"] =
                                pendingEdit.Challenge.Id,

                            ["captchaword"] = token
                        });
                }
                else if (type == "error")
                {
                    completion.TrySetException(
                        new InvalidOperationException(
                            "hCaptcha verification encountered an error."));
                }
                else if (type == "expired")
                {
                    completion.TrySetException(
                        new InvalidOperationException(
                            "The hCaptcha verification expired. Please try again."));
                }
            }
            catch (JsonException)
            {
                // Ignore messages that are not valid provider messages.
            }
            catch (KeyNotFoundException)
            {
                // Ignore messages that do not contain the expected fields.
            }
        }

        using CancellationTokenRegistration registration =
            cancellationToken.Register(
                () => completion.TrySetCanceled(cancellationToken));

        webView.WebMessageReceived += OnWebMessageReceived;

        try
        {
            string html = $$"""
                <!DOCTYPE html>
                <html>
                <head>
                    <meta charset="utf-8">
                    <meta name="viewport"
                          content="width=device-width, initial-scale=1">

                    <script src="{{HCaptchaScriptUrl}}"
                            async defer></script>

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
                                invokeCSharpAction(JSON.stringify(message));
                            }
                        }

                        function initializeCaptcha() {
                            if (typeof hcaptcha === "undefined") {
                                setTimeout(initializeCaptcha, 250);
                                return;
                            }

                            hcaptcha.render("captcha", {
                                sitekey: "{{encodedSiteKey}}",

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
                        }

                        window.addEventListener(
                            "load",
                            initializeCaptcha);
                    </script>
                </body>
                </html>
                """;

            webView.NavigateToString(html, baseUri);

            return await completion.Task.ConfigureAwait(false);
        }
        finally
        {
            webView.WebMessageReceived -= OnWebMessageReceived;
        }
    }
}