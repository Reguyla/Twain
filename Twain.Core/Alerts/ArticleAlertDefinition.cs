namespace Twain.Core.Alerts;

/// <summary>
/// Defines the metadata associated with a supported article alert.
/// </summary>
/// <param name="Id">
/// The unique identifier of the alert.
/// </param>
/// <param name="Description">
/// The user-facing description of the alert.
/// </param>
/// <param name="Severity">
/// The default severity of the alert.
/// </param>
public sealed record ArticleAlertDefinition(
    ArticleAlertId Id,
    string Description,
    ArticleAlertSeverity Severity);