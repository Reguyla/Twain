namespace Twain.Core.Profiles;

/// <summary>
/// Represents the non-secret metadata associated with
/// a saved user profile.
/// </summary>
/// <remarks>
/// Authentication credentials are stored separately
/// using a secure credential provider.
/// </remarks>
public sealed class ProfileMetadata
{
    /// <summary>
    /// Gets or sets the profile identifier.
    /// </summary>
    public int ID { get; set; } = -1;

    /// <summary>
    /// Gets or sets the permanent credential identifier
    /// associated with the profile.
    /// </summary>
    /// <remarks>
    /// This identifier must remain unchanged throughout
    /// the lifetime of the profile.
    /// </remarks>
    public Guid CredentialID { get; set; }

    /// <summary>
    /// Gets or sets the revision identifier associated
    /// with the current persisted profile metadata.
    /// </summary>
    /// <remarks>
    /// A new revision identifier is assigned whenever
    /// the profile metadata is saved through the profile store.
    /// </remarks>
    public Guid RevisionID { get; set; }

    /// <summary>
    /// Indicates whether the saved credential must be
    /// replaced before it can be used for authentication.
    /// </summary>
    /// <remarks>
    /// This flag is set during backup recovery because
    /// restored metadata may not describe the account
    /// associated with the currently stored credential.
    /// </remarks>
    public bool RequiresCredentialVerification { get; set; }

    /// <summary>
    /// Gets or sets the username associated with the profile.
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the default settings profile associated
    /// with the account.
    /// </summary>
    public string DefaultSettings { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the notes associated with the profile.
    /// </summary>
    public string Notes { get; set; } = string.Empty;
}