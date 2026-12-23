namespace Twain.Core.Profiles;

/// <summary>
/// Creates metadata for new saved profiles.
/// </summary>
public static class ProfileMetadataFactory
{
    /// <summary>
    /// Creates metadata for a new profile using a permanent
    /// credential identifier.
    /// </summary>
    public static ProfileMetadata Create(
        int profileId,
        string username,
        string defaultSettings = "",
        string notes = "")
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(
            profileId);

        ArgumentException.ThrowIfNullOrWhiteSpace(
            username);

        ArgumentNullException.ThrowIfNull(
            defaultSettings);

        ArgumentNullException.ThrowIfNull(
            notes);

        return new ProfileMetadata
        {
            ID = profileId,

            CredentialID = Guid.NewGuid(),

            Username = username,

            DefaultSettings = defaultSettings,

            Notes = notes
        };
    }
}