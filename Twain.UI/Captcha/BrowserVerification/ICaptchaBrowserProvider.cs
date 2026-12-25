using Avalonia.Controls;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Twain.Core.API.Captcha;

namespace Twain.UI.Captcha.BrowserVerification;

/// <summary>
/// Defines a browser-based CAPTCHA verification provider.
/// </summary>
public interface ICaptchaBrowserProvider
{
    /// <summary>
    /// Gets the CAPTCHA provider handled by this implementation.
    /// </summary>
    CaptchaProvider Provider { get; }

    /// <summary>
    /// Initializes the browser challenge and collects
    /// the verification response.
    /// </summary>
    /// <param name="webView">
    /// The browser control used to display the challenge.
    /// </param>
    /// <param name="pendingEdit">
    /// The pending edit and associated CAPTCHA challenge
    /// returned by MediaWiki.
    /// </param>
    /// <param name="cancellationToken">
    /// Token used to cancel verification.
    /// </param>
    /// <returns>
    /// The verification parameters required for submission.
    /// </returns>
    Task<IReadOnlyDictionary<string, string>> CollectResponseAsync(
        NativeWebView webView,
        CaptchaPendingEdit pendingEdit,
        CancellationToken cancellationToken);
}