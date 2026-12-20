namespace Twain.Core;

/// <summary>
/// Describes a user-facing notification generated
/// by an editing session.
/// </summary>
/// <remarks>
/// Contains notification content without introducing
/// dependencies on a particular user interface framework.
/// </remarks>
public sealed class SessionNotificationEventArgs : EventArgs
{
    /// <summary>
    /// Initializes a session notification.
    /// </summary>
    /// <param name="title">The notification title.</param>
    /// <param name="message">The notification content.</param>
    /// <param name="severity">The notification severity.</param>
    public SessionNotificationEventArgs(
        string title,
        string message,
        SessionNotificationSeverity severity)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(message);

        Title = title;
        Message = message;
        Severity = severity;
    }

    /// <summary>
    /// Gets the notification title.
    /// </summary>
    public string Title { get; }

    /// <summary>
    /// Gets the notification content.
    /// </summary>
    public string Message { get; }

    /// <summary>
    /// Gets the notification severity.
    /// </summary>
    public SessionNotificationSeverity Severity { get; }
}