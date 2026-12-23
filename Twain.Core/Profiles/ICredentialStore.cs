namespace Twain.Core.Profiles;

/// <summary>
/// Defines secure storage operations for profile credentials.
/// </summary>
/// <remarks>
/// Implementations must not silently fall back to plaintext
/// credential storage when secure storage is unavailable.
///
/// Credentials are associated with permanent credential
/// identifiers rather than usernames or numeric profile IDs.
/// </remarks>
public interface ICredentialStore
{
    /// <summary>
    /// Gets whether secure credential storage is available
    /// on the current system.
    /// </summary>
    bool IsAvailable { get; }

    /// <summary>
    /// Determines whether a saved password exists for the
    /// specified credential identifier.
    /// </summary>
    bool HasPassword(Guid credentialId);

    /// <summary>
    /// Retrieves the saved password associated with the
    /// specified credential identifier.
    /// </summary>
    /// <returns>
    /// The saved password, or <see langword="null"/> if no
    /// password is stored.
    /// </returns>
    string? GetPassword(Guid credentialId);

    /// <summary>
    /// Securely stores or replaces the password associated
    /// with the specified credential identifier.
    /// </summary>
    void SetPassword(Guid credentialId, string password);

    /// <summary>
    /// Removes the saved password associated with the
    /// specified credential identifier.
    /// </summary>
    void DeletePassword(Guid credentialId);
}