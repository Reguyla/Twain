namespace Twain.Core.Alerts;

/// <summary>
/// Represents a detected article alert at a specific
/// location within the article text.
/// </summary>
/// <param name="AlertId">
/// The identifier of the detected alert.
/// </param>
/// <param name="Severity">
/// The severity of the detected alert.
/// </param>
/// <param name="Message">
/// The diagnostic message displayed to the user.
/// </param>
/// <param name="Offset">
/// The zero-based character offset within the article text.
/// </param>
/// <param name="Length">
/// The length of the affected text.
/// </param>
public sealed record ArticleAlertMarker(
    ArticleAlertId AlertId,
    ArticleAlertSeverity Severity,
    string Message,
    int Offset,
    int Length);