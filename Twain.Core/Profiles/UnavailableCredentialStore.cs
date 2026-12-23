namespace Twain.Core.Profiles;

/// <summary>
/// Represents a system on which secure credential storage
/// is unavailable.
/// </summary>
/// <remarks>
/// This provider allows profiles to exist without saved
/// passwords and prevents insecure credential persistence.
/// </remarks>
public sealed class UnavailableCredentialStore : ICredentialStore
{
    /// <inheritdoc />
    public bool IsAvailable => false;

    /// <inheritdoc />
    public bool HasPassword(int profileId)
    {
        ValidateProfileID(profileId);

        return false;
    }

    /// <inheritdoc />
    public string? GetPassword(int profileId)
    {
        ValidateProfileID(profileId);

        return null;
    }

    /// <inheritdoc />
    public void SetPassword(
        int profileId,
        string password)
    {
        ValidateProfileID(profileId);

        ArgumentException.ThrowIfNullOrEmpty(password);

        throw new PlatformNotSupportedException(
            "Secure credential storage is unavailable " +
            "on the current system.");
    }

    /// <inheritdoc />
    public void DeletePassword(int profileId)
    {
        ValidateProfileID(profileId);

        // No credentials are stored by this provider.
    }

    /// <summary>
    /// Validates the supplied profile identifier.
    /// </summary>
    private static void ValidateProfileID(int profileId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(
            profileId);
    }
}