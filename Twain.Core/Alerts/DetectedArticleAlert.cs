namespace Twain.Core.Alerts;

/// <summary>
/// Represents an article alert detected during article evaluation.
/// </summary>
/// <param name="Definition">
/// The definition of the detected article alert.
/// </param>
/// <param name="Message">
/// The user-facing message describing the detected condition.
/// </param>
public sealed record DetectedArticleAlert(
    ArticleAlertDefinition Definition,
    string Message)
{
    /// <summary>
    /// Gets the identifier of the detected alert.
    /// </summary>
    public ArticleAlertId Id => Definition.Id;

    /// <summary>
    /// Gets the severity of the detected alert.
    /// </summary>
    public ArticleAlertSeverity Severity =>
        Definition.Severity;

    /// <summary>
    /// Gets the standard description of the detected alert.
    /// </summary>
    public string Description =>
        Definition.Description;
}