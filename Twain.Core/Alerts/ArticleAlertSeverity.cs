namespace Twain.Core.Alerts;

/// <summary>
/// Defines the severity of an article alert.
/// </summary>
public enum ArticleAlertSeverity
{
    /// <summary>
    /// A potentially malformed or invalid article structure.
    /// </summary>
    Error = 1,

    /// <summary>
    /// A potential problem requiring editorial review.
    /// </summary>
    Warning = 2,

    /// <summary>
    /// An informational or maintenance consideration.
    /// </summary>
    Information = 3,

    /// <summary>
    /// Additional editorial guidance.
    /// </summary>
    Hint = 4
}