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

    public int CredentialCount => _passwords.Count;

    public int GetPasswordAttempts { get; private set; }

    public int SetPasswordAttempts { get; private set; }

    public int DeletePasswordAttempts { get; private set; }

    public Exception? GetPasswordException { get; set; }

    public Exception? SetPasswordException { get; set; }

    public Exception? DeletePasswordException { get; set; }

    public bool HasPassword(Guid credentialId)
    {
        ValidateCredentialID(credentialId);

        return _passwords.ContainsKey(credentialId);
    }

    public string? GetPassword(Guid credentialId)
    {
        ValidateCredentialID(credentialId);

        GetPasswordAttempts++;

        if (GetPasswordException is not null)
            throw GetPasswordException;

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

        SetPasswordAttempts++;

        if (SetPasswordException is not null)
            throw SetPasswordException;

        _passwords[credentialId] = password;
    }

    public void DeletePassword(Guid credentialId)
    {
        ValidateCredentialID(credentialId);

        DeletePasswordAttempts++;

        if (DeletePasswordException is not null)
            throw DeletePasswordException;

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