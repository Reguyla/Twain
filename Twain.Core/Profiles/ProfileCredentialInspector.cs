namespace Twain.Core.Profiles;

/// <summary>
/// Performs read-only assessments of saved profile credentials.
/// </summary>
/// <remarks>
/// Credential inspection does not retrieve passwords,
/// modify credentials, or verify authentication with a wiki.
/// </remarks>
public sealed class ProfileCredentialInspector
{
    private readonly ICredentialStore _credentialStore;

    private static readonly object _syncRoot =
        ProfileStorageSynchronization.SyncRoot;

    public ProfileCredentialInspector(
        ICredentialStore credentialStore)
    {
        ArgumentNullException.ThrowIfNull(
            credentialStore);

        _credentialStore = credentialStore;
    }

    /// <summary>
    /// Assesses credential availability for an individual profile.
    /// </summary>
    public ProfileCredentialAssessment Inspect(
        ProfileMetadata metadata)
    {
        ArgumentNullException.ThrowIfNull(metadata);

        ValidateMetadata(metadata);

        lock (_syncRoot)
        {
            using IDisposable storageLock =
                ProfileStorageSynchronization.Acquire();

            return InspectCredential(metadata);
        }
    }

    /// <summary>
    /// Assesses credential availability for all profiles
    /// in a metadata document.
    /// </summary>
    public IReadOnlyList<ProfileCredentialAssessment> InspectAll(
        ProfileStorageDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        ArgumentNullException.ThrowIfNull(
            document.Profiles);

        foreach (ProfileMetadata metadata in document.Profiles)
        {
            ArgumentNullException.ThrowIfNull(metadata);

            ValidateMetadata(metadata);
        }

        lock (_syncRoot)
        {
            using IDisposable storageLock =
                ProfileStorageSynchronization.Acquire();

            List<ProfileCredentialAssessment> results = new();

            foreach (ProfileMetadata metadata in document.Profiles)
            {
                results.Add(
                    InspectCredential(metadata));
            }

            return results.AsReadOnly();
        }
    }

    private ProfileCredentialAssessment InspectCredential(
        ProfileMetadata metadata)
    {
        ProfileCredentialStatus status;

        try
        {
            if (!_credentialStore.IsAvailable)
            {
                status =
                    ProfileCredentialStatus.ProviderUnavailable;
            }
            else
            {
                status = _credentialStore.HasPassword(
                    metadata.CredentialID)
                    ? ProfileCredentialStatus.PresentUnverified
                    : ProfileCredentialStatus.Missing;
            }
        }
        catch (Exception exception) when (
            exception is not OperationCanceledException &&
            exception is not OutOfMemoryException)
        {
            // Do not expose credential provider exception
            // messages in assessment results.
            status =
                ProfileCredentialStatus.VerificationFailed;
        }

        return new ProfileCredentialAssessment(
            metadata.ID,
            metadata.CredentialID,
            metadata.Username,
            status);
    }

    private static void ValidateMetadata(
        ProfileMetadata metadata)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(
            metadata.ID);

        if (metadata.CredentialID == Guid.Empty)
        {
            throw new ArgumentException(
                "The profile credential identifier is invalid.",
                nameof(metadata));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(
            metadata.Username);
    }
}