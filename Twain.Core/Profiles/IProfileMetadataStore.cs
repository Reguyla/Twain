namespace Twain.Core.Profiles;

/// <summary>
/// Defines persistence operations for non-secret
/// profile metadata.
/// </summary>
public interface IProfileMetadataStore
{
    /// <summary>
    /// Loads the persistent profile metadata document.
    /// </summary>
    ProfileStorageDocument Load();

    /// <summary>
    /// Persists the supplied profile metadata document.
    /// </summary>
    void Save(ProfileStorageDocument document);
}