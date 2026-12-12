namespace Twain.Core.API.Captcha;

/// <summary>
/// Preserves an edit that was rejected because the server
/// requires CAPTCHA verification.
/// </summary>
/// <remarks>
/// Retains the original editing context and submitted edit
/// parameters for subsequent CAPTCHA verification attempts.
/// </remarks>
public sealed class CaptchaPendingEdit
{
    /// <summary>
    /// Initializes a pending CAPTCHA edit using the original
    /// editing context and submitted edit parameters.
    /// </summary>
    public CaptchaPendingEdit(
        CaptchaEditContext context,
        string pageText,
        string summary,
        bool minor,
        WatchOptions watch,
        string contentModel,
        CaptchaChallenge challenge)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(pageText);
        ArgumentNullException.ThrowIfNull(summary);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentModel);
        ArgumentNullException.ThrowIfNull(challenge);

        Context = context;
        PageText = pageText;
        Summary = summary;
        Minor = minor;
        Watch = watch;
        ContentModel = contentModel;
        Challenge = challenge;
    }

    /// <summary>
    /// The original wiki, authentication, page, and revision
    /// context captured before the edit was submitted.
    /// </summary>
    public CaptchaEditContext Context { get; }

    /// <summary>
    /// The title of the page being edited.
    /// </summary>
    public string PageTitle => Context.PageTitle;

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