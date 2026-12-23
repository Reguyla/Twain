namespace Twain.Core.Profiles;

/// <summary>
/// Represents the persistent, non-secret metadata associated
/// with a saved user profile.
/// </summary>
/// <remarks>
/// Authentication credentials must be stored separately using
/// a secure credential storage provider.
/// </remarks>
public sealed class ProfileMetadata
{
    /// <summary>
    /// Gets or sets the profile identifier.
    /// </summary>
    public int ID { get; set; } = -1;

    /// <summary>
    /// Gets or sets the username associated with the profile.
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the default settings associated with the profile.
    /// </summary>
    public string DefaultSettings { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the notes associated with the profile.
    /// </summary>
    public string Notes { get; set; } = string.Empty;
}