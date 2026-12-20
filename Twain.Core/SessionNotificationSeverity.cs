namespace Twain.Core;

/// <summary>
/// Identifies the severity of a notification generated
/// by an editing session.
/// </summary>
public enum SessionNotificationSeverity
{
    /// <summary>
    /// Provides informational content to the user.
    /// </summary>
    Information,

    /// <summary>
    /// Indicates a condition that may require user attention.
    /// </summary>
    Warning,

    /// <summary>
    /// Indicates an error encountered during a session operation.
    /// </summary>
    Error
}