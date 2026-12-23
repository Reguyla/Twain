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
    public bool HasPassword(Guid credentialId)
    {
        ValidateCredentialID(credentialId);

        return false;
    }

    /// <inheritdoc />
    public string? GetPassword(Guid credentialId)
    {
        ValidateCredentialID(credentialId);

        return null;
    }

    /// <inheritdoc />
    public void SetPassword(
        Guid credentialId,
        string password)
    {
        ValidateCredentialID(credentialId);

        ArgumentException.ThrowIfNullOrEmpty(password);

        throw new PlatformNotSupportedException(
            "Secure credential storage is unavailable " +
            "on the current system.");
    }

    /// <inheritdoc />
    public void DeletePassword(Guid credentialId)
    {
        ValidateCredentialID(credentialId);

        // No credentials are stored by this provider.
    }

    /// <summary>
    /// Validates the supplied credential identifier.
    /// </summary>
    private static void ValidateCredentialID(
        Guid credentialId)
    {
        if (credentialId == Guid.Empty)
        {
            throw new ArgumentException(
                "The credential identifier cannot be empty.",
                nameof(credentialId));
        }
    }
}