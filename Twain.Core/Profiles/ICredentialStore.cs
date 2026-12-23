namespace Twain.Core.Profiles;

/// <summary>
/// Defines secure storage operations for profile credentials.
/// </summary>
/// <remarks>
/// Implementations must not silently fall back to plaintext
/// credential storage when secure storage is unavailable.
///
/// Credentials must be associated with a unique profile
/// identifier rather than a username.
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
    /// specified profile.
    /// </summary>
    /// <param name="profileId">The profile identifier.</param>
    /// <returns>
    /// Whether a saved password exists.
    /// </returns>
    bool HasPassword(int profileId);

    /// <summary>
    /// Retrieves the saved password for the specified profile.
    /// </summary>
    /// <param name="profileId">The profile identifier.</param>
    /// <returns>
    /// The saved password, or <see langword="null"/> if no
    /// password is stored.
    /// </returns>
    string? GetPassword(int profileId);

    /// <summary>
    /// Securely stores or replaces the password associated
    /// with the specified profile.
    /// </summary>
    /// <param name="profileId">The profile identifier.</param>
    /// <param name="password">The password to store.</param>
    void SetPassword(int profileId, string password);

    /// <summary>
    /// Removes the saved password associated with the
    /// specified profile.
    /// </summary>
    /// <param name="profileId">The profile identifier.</param>
    void DeletePassword(int profileId);
}