namespace Twain.UI.Profiles;

/// <summary>
/// Represents a profile displayed in the profiles window.
/// </summary>
/// <remarks>
/// Retains profile identity and revision information
/// without retaining authentication credentials.
/// </remarks>
public sealed class ProfileListItem
{
    public int ID { get; init; }

    /// <summary>
    /// Gets the permanent identity of the displayed profile.
    /// </summary>
    public Guid CredentialID { get; init; }

    /// <summary>
    /// Gets the revision of the displayed profile.
    /// </summary>
    public Guid RevisionID { get; init; }

    public string Username { get; init; } = string.Empty;

    public string PasswordSaved { get; init; } = string.Empty;

    public string DefaultSettings { get; init; } = string.Empty;

    public string Notes { get; init; } = string.Empty;
}