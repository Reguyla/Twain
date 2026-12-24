namespace Twain.Core.Profiles;

/// <summary>
/// Describes the profiles available for recovery
/// from a profile metadata backup.
/// </summary>
/// <remarks>
/// A recovery preview is informational and does not
/// modify metadata or credentials.
///
/// Credential availability does not establish that
/// a credential belongs to the restored account.
/// </remarks>
public sealed record ProfileStorageRecoveryPreview(
    ProfileStorageHealth StorageHealth,
    IReadOnlyList<ProfileCredentialAssessment> Profiles,
    int? LastUsedProfileID,
    int HighestAllocatedProfileID)
{
    public int ProfileCount =>
        Profiles.Count;

    public int PresentCredentialCount =>
        Profiles.Count(profile =>
            profile.Status ==
                ProfileCredentialStatus.PresentUnverified);

    public int MissingCredentialCount =>
        Profiles.Count(profile =>
            profile.Status ==
                ProfileCredentialStatus.Missing);

    public int UnavailableCredentialCount =>
        Profiles.Count(profile =>
            profile.Status ==
                ProfileCredentialStatus.ProviderUnavailable);

    public int FailedVerificationCount =>
        Profiles.Count(profile =>
            profile.Status ==
                ProfileCredentialStatus.VerificationFailed);
}