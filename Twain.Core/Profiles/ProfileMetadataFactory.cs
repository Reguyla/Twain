using System;

namespace Twain.Core.Profiles;

/// <summary>
/// Creates metadata for newly allocated profiles.
/// </summary>
public static class ProfileMetadataFactory
{
    /// <summary>
    /// Creates a profile with unique credential and
    /// revision identifiers.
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

            RevisionID = Guid.NewGuid(),

            Username = username,

            DefaultSettings = defaultSettings,

            Notes = notes
        };
    }
}