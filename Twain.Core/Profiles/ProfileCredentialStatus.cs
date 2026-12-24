namespace Twain.Core.Profiles;

/// <summary>
/// Describes the availability of a profile's saved credential.
/// </summary>
public enum ProfileCredentialStatus
{
    /// <summary>
    /// No saved credential exists.
    /// </summary>
    Missing,

    /// <summary>
    /// A saved credential exists, but its association
    /// with the account has not been verified.
    /// </summary>
    PresentUnverified,

    /// <summary>
    /// Secure credential storage is unavailable.
    /// </summary>
    ProviderUnavailable,

    /// <summary>
    /// Credential availability could not be determined
    /// because the provider encountered an error.
    /// </summary>
    VerificationFailed
}