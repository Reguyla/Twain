namespace Twain.Core.Profiles;

/// <summary>
/// Represents the versioned persistent profile storage document.
/// </summary>
public sealed class ProfileStorageDocument
{
    /// <summary>
    /// Identifies the currently supported profile storage schema.
    /// </summary>
    public const int CurrentSchemaVersion = 1;

    /// <summary>
    /// Gets or sets the schema version of the storage document.
    /// </summary>
    public int SchemaVersion { get; set; }

    /// <summary>
    /// Gets or sets the highest profile identifier ever allocated.
    /// </summary>
    /// <remarks>
    /// Profile identifiers must not be reused after deletion to
    /// preserve stable profile identity and prevent stale profile
    /// references from identifying newly created profiles.
    ///
    /// Secure credentials are associated with separate permanent
    /// credential identifiers.
    /// </remarks>
    public int HighestAllocatedProfileID { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the last-used profile.
    /// </summary>
    public int? LastUsedProfileID { get; set; }

    /// <summary>
    /// Gets or sets the collection of saved profile metadata.
    /// </summary>
    public List<ProfileMetadata> Profiles { get; set; } = new();
}