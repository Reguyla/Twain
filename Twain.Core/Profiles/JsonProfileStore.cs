namespace Twain.Core.Profiles;

/// <summary>
/// Coordinates JSON-based profile metadata persistence
/// and secure credential storage.
/// </summary>
/// <remarks>
/// Profile metadata and authentication credentials are
/// persisted independently.
///
/// This provider must not be activated until all storage
/// operations and consistency safeguards are implemented.
/// </remarks>
public sealed class JsonProfileStore : IProfileStore
{
    private readonly JsonProfileMetadataStore _metadataStore;

    private readonly ICredentialStore _credentialStore;

    private readonly object _syncRoot = new();

    /// <summary>
    /// Initializes a profile store using the specified
    /// metadata and credential providers.
    /// </summary>
    public JsonProfileStore(
        JsonProfileMetadataStore metadataStore,
        ICredentialStore credentialStore)
    {
        ArgumentNullException.ThrowIfNull(metadataStore);
        ArgumentNullException.ThrowIfNull(credentialStore);

        _metadataStore = metadataStore;
        _credentialStore = credentialStore;
    }

    /// <inheritdoc />
    public IReadOnlyList<Profile> GetProfiles()
    {
        lock (_syncRoot)
        {
            ProfileStorageDocument document =
                _metadataStore.Load();

            return document.Profiles
                .Select(CreateProfile)
                .ToList();
        }
    }

    /// <inheritdoc />
    public Profile? GetProfile(int id)
    {
        if (id <= 0)
            return null;

        lock (_syncRoot)
        {
            ProfileStorageDocument document =
                _metadataStore.Load();

            ProfileMetadata? metadata =
                FindMetadata(document, id);

            return metadata is null
                ? null
                : CreateProfile(metadata);
        }
    }

    /// <inheritdoc />
    public Profile? GetProfile(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return null;

        lock (_syncRoot)
        {
            ProfileStorageDocument document =
                _metadataStore.Load();

            ProfileMetadata? metadata =
                document.Profiles.FirstOrDefault(
                    profile => string.Equals(
                        profile.Username,
                        username,
                        StringComparison.Ordinal));

            return metadata is null
                ? null
                : CreateProfile(metadata);
        }
    }

    /// <inheritdoc />
    public string GetUsername(int id)
    {
        if (id <= 0)
            return string.Empty;

        lock (_syncRoot)
        {
            ProfileStorageDocument document =
                _metadataStore.Load();

            return FindMetadata(document, id)?.Username
                ?? string.Empty;
        }
    }

    /// <inheritdoc />
    public string GetPassword(int id)
    {
        if (id <= 0)
            return string.Empty;

        lock (_syncRoot)
        {
            ProfileStorageDocument document =
                _metadataStore.Load();

            ProfileMetadata? metadata =
                FindMetadata(document, id);

            return metadata is null
                ? string.Empty
                : ReadPassword(metadata);
        }
    }

    /// <inheritdoc />
    public void SaveProfile(Profile profile) =>
        throw new NotSupportedException(
            "Profile persistence is not yet implemented.");

    /// <inheritdoc />
    public void DeleteProfile(int id) =>
        throw new NotSupportedException(
            "Profile deletion is not yet implemented.");

    /// <inheritdoc />
    public void SetPassword(
        int id,
        string password) =>
        throw new NotSupportedException(
            "Password persistence is not yet implemented.");

    /// <inheritdoc />
    public string LastUsedAccount
    {
        get => throw new NotSupportedException(
            "Last-used account retrieval is not yet implemented.");

        set => throw new NotSupportedException(
            "Last-used account persistence is not yet implemented.");
    }

    /// <summary>
    /// Finds metadata associated with a numeric profile identifier.
    /// </summary>
    private static ProfileMetadata? FindMetadata(
        ProfileStorageDocument document,
        int id) =>
        document.Profiles.FirstOrDefault(
            profile => profile.ID == id);

    /// <summary>
    /// Creates an application-facing profile from persisted
    /// metadata and its associated secure credential.
    /// </summary>
    private Profile CreateProfile(
        ProfileMetadata metadata) =>
        new()
        {
            ID = metadata.ID,

            Username = metadata.Username,

            Password = ReadPassword(metadata),

            DefaultSettings = metadata.DefaultSettings,

            Notes = metadata.Notes
        };

    /// <summary>
    /// Retrieves the password associated with profile metadata.
    /// </summary>
    private string ReadPassword(
        ProfileMetadata metadata)
    {
        if (!_credentialStore.IsAvailable)
            return string.Empty;

        return _credentialStore.GetPassword(
            metadata.CredentialID)
            ?? string.Empty;
    }
}