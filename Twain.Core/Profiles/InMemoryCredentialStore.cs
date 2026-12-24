using Twain.Core.Profiles;

namespace Twain.Tests.Profiles;

/// <summary>
/// Provides temporary in-memory credential storage for
/// profile storage unit tests.
/// </summary>
/// <remarks>
/// This provider is intended exclusively for testing.
/// It must never be used for production credential storage.
/// </remarks>
internal sealed class InMemoryCredentialStore : ICredentialStore
{
    private readonly Dictionary<Guid, string> _passwords =
        new();

    public bool IsAvailable => true;

    public bool HasPassword(Guid credentialId)
    {
        ValidateCredentialID(credentialId);

        return _passwords.ContainsKey(credentialId);
    }

    public string? GetPassword(Guid credentialId)
    {
        ValidateCredentialID(credentialId);

        return _passwords.TryGetValue(
            credentialId,
            out string? password)
                ? password
                : null;
    }

    public void SetPassword(
        Guid credentialId,
        string password)
    {
        ValidateCredentialID(credentialId);

        ArgumentException.ThrowIfNullOrEmpty(password);

        _passwords[credentialId] = password;
    }

    public void DeletePassword(Guid credentialId)
    {
        ValidateCredentialID(credentialId);

        _passwords.Remove(credentialId);
    }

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