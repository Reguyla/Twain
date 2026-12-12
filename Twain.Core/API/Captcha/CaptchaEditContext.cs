using System;

namespace Twain.Core.API.Captcha;

/// <summary>
/// Represents the original wiki, authentication, page, and revision
/// context associated with an edit that may require CAPTCHA verification.
/// </summary>
/// <remarks>
/// The context is captured before the original edit submission and
/// retained for subsequent CAPTCHA verification attempts.
///
/// This model does not contain authentication credentials, cookies,
/// edit tokens, or CAPTCHA verification responses.
/// </remarks>
public sealed class CaptchaEditContext
{
    /// <summary>
    /// Initializes an immutable snapshot of the original editing context.
    /// </summary>
    public CaptchaEditContext(
        string apiUrl,
        int userId,
        string userName,
        Guid authenticationSessionId,
        string pageTitle,
        long pageId,
        long revisionId,
        string baseTimestamp,
        string startTimestamp)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(apiUrl);
        ArgumentNullException.ThrowIfNull(userName);
        ArgumentException.ThrowIfNullOrWhiteSpace(pageTitle);
        ArgumentNullException.ThrowIfNull(baseTimestamp);
        ArgumentNullException.ThrowIfNull(startTimestamp);

        if (!Uri.TryCreate(
                apiUrl,
                UriKind.Absolute,
                out Uri endpoint) ||
            (endpoint.Scheme != Uri.UriSchemeHttp &&
             endpoint.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException(
                "A valid HTTP or HTTPS API endpoint is required.",
                nameof(apiUrl));
        }

        if (userId < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(userId));
        }

        if (authenticationSessionId == Guid.Empty)
        {
            throw new ArgumentException(
                "An authentication session identifier is required.",
                nameof(authenticationSessionId));
        }

        if (pageId < -1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pageId));
        }

        if (revisionId < -1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(revisionId));
        }

        ApiUrl = apiUrl;
        UserId = userId;
        UserName = userName;
        AuthenticationSessionId = authenticationSessionId;
        PageTitle = pageTitle;
        PageId = pageId;
        RevisionId = revisionId;
        BaseTimestamp = baseTimestamp;
        StartTimestamp = startTimestamp;
    }

    /// <summary>
    /// Gets the original MediaWiki API endpoint.
    /// </summary>
    public string ApiUrl { get; }

    /// <summary>
    /// Gets the original MediaWiki user identifier.
    /// </summary>
    public int UserId { get; }

    /// <summary>
    /// Gets the original MediaWiki username.
    /// </summary>
    public string UserName { get; }

    /// <summary>
    /// Gets the locally tracked authentication session identifier.
    /// </summary>
    public Guid AuthenticationSessionId { get; }

    /// <summary>
    /// Gets the original page title.
    /// </summary>
    public string PageTitle { get; }

    /// <summary>
    /// Gets the original MediaWiki page identifier.
    /// </summary>
    public long PageId { get; }

    /// <summary>
    /// Gets the original MediaWiki revision identifier.
    /// </summary>
    public long RevisionId { get; }

    /// <summary>
    /// Gets the original base revision timestamp used for
    /// edit conflict detection.
    /// </summary>
    public string BaseTimestamp { get; }

    /// <summary>
    /// Gets the original editing session start timestamp.
    /// </summary>
    public string StartTimestamp { get; }
}