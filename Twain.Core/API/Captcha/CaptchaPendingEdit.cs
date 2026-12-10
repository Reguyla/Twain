
namespace Twain.Core.API.Captcha;

/// <summary>
/// Preserves an edit that was rejected because the server
/// requires CAPTCHA verification.
/// </summary>
public sealed class CaptchaPendingEdit
{
    public CaptchaPendingEdit(
        string pageTitle,
        string pageText,
        string summary,
        bool minor,
        WatchOptions watch,
        string contentModel,
        CaptchaChallenge challenge)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pageTitle);
        ArgumentNullException.ThrowIfNull(pageText);
        ArgumentNullException.ThrowIfNull(summary);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentModel);
        ArgumentNullException.ThrowIfNull(challenge);

        PageTitle = pageTitle;
        PageText = pageText;
        Summary = summary;
        Minor = minor;
        Watch = watch;
        ContentModel = contentModel;
        Challenge = challenge;
    }

    /// <summary>
    /// The title of the page being edited.
    /// </summary>
    public string PageTitle { get; }

    /// <summary>
    /// The exact article text submitted to the server.
    /// </summary>
    public string PageText { get; }

    /// <summary>
    /// The finalized edit summary submitted to the server.
    /// </summary>
    public string Summary { get; }

    /// <summary>
    /// Whether the edit is marked as minor.
    /// </summary>
    public bool Minor { get; }

    /// <summary>
    /// The requested watchlist behavior.
    /// </summary>
    public WatchOptions Watch { get; }

    /// <summary>
    /// The content model of the submitted article.
    /// </summary>
    public string ContentModel { get; }

    /// <summary>
    /// The CAPTCHA challenge returned by the server.
    /// </summary>
    public CaptchaChallenge Challenge { get; }
}
