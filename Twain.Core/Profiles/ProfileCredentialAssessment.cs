namespace Twain.Core.Profiles;

/// <summary>
/// Describes the availability of a saved credential
/// associated with profile metadata.
/// </summary>
/// <remarks>
/// This result does not contain passwords or other
/// authentication secrets.
/// </remarks>
public sealed record ProfileCredentialAssessment(
    int ProfileID,
    Guid CredentialID,
    string Username,
    ProfileCredentialStatus Status)
{
    /// <summary>
    /// Indicates whether a saved credential was found.
    /// </summary>
    public bool HasStoredCredential =>
        Status == ProfileCredentialStatus.PresentUnverified;

    /// <summary>
    /// Indicates whether credential availability
    /// was successfully determined.
    /// </summary>
    public bool AvailabilityKnown =>
        Status == ProfileCredentialStatus.Missing ||
        Status == ProfileCredentialStatus.PresentUnverified;
}