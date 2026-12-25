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
    private readonly IProfileMetadataStore _metadataStore;

    private readonly ICredentialStore _credentialStore;

    private static readonly object _syncRoot =
        ProfileStorageSynchronization.SyncRoot;

    /// <summary>
    /// Initializes a profile store using the specified
    /// metadata and credential providers.
    /// </summary>
    public JsonProfileStore(
    IProfileMetadataStore metadataStore,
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
            using IDisposable storageLock =
                ProfileStorageSynchronization.Acquire();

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
            using IDisposable storageLock =
                ProfileStorageSynchronization.Acquire();

            ProfileStorageDocument document =
                _metadataStore.Load();

            ProfileMetadata? metadata =
                FindMetadata(document, id);

            return metadata is null
                ? null
                : CreateProfile(metadata);
        }
    }

    /// <summary>
    /// Retrieves a profile after verifying its permanent
    /// identity and revision identifiers.
    /// </summary>
    /// <remarks>
    /// Identity and revision validation are completed before
    /// retrieving any associated authentication credentials.
    /// </remarks>
    public Profile GetProfile(
        int id,
        Guid credentialId,
        Guid revisionId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);

        lock (_syncRoot)
        {
            using IDisposable storageLock =
                ProfileStorageSynchronization.Acquire();

            ProfileStorageDocument document =
                _metadataStore.Load();

            ProfileMetadata metadata =
                FindMetadata(document, id)
                ?? throw new InvalidOperationException(
                    $"Profile {id} no longer exists.");

            Profile identity = new()
            {
                ID = id,
                CredentialID = credentialId,
                RevisionID = revisionId
            };

            ValidateProfileIdentity(
                identity,
                metadata);

            ValidateProfileRevision(
                identity,
                metadata);

            return CreateProfile(metadata);
        }
    }

    /// <inheritdoc />
    public Profile? GetProfile(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return null;

        lock (_syncRoot)
        {
            using IDisposable storageLock =
                ProfileStorageSynchronization.Acquire();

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
            using IDisposable storageLock =
                ProfileStorageSynchronization.Acquire();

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
            using IDisposable storageLock =
                ProfileStorageSynchronization.Acquire();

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
    public void SaveProfile(Profile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        ValidateProfile(profile);

        lock (_syncRoot)
        {
            using IDisposable storageLock =
                ProfileStorageSynchronization.Acquire();

            ProfileStorageDocument document =
                _metadataStore.Load();

            bool isNewProfile = profile.ID == -1;

            ProfileMetadata metadata;

            string? previousPassword = null;

            if (isNewProfile)
            {
                if (profile.CredentialID != Guid.Empty ||
                    profile.RevisionID != Guid.Empty)
                {
                    throw new InvalidOperationException(
                        "An unsaved profile cannot already have " +
                        "persistent identity or revision identifiers.");
                }

                int profileId =
                    ProfileIdAllocator.Allocate(document);

                metadata = ProfileMetadataFactory.Create(
                    profileId,
                    profile.Username,
                    profile.DefaultSettings,
                    profile.Notes);

                document.Profiles.Add(metadata);
            }
            else
            {
                metadata = FindMetadata(document, profile.ID)
                    ?? throw new InvalidOperationException(
                        $"Profile {profile.ID} does not exist.");

                ValidateProfileIdentity(profile, metadata);

                ValidateProfileRevision(profile, metadata);

                if (metadata.RequiresCredentialVerification &&
                    !string.IsNullOrEmpty(profile.Password))
                {
                    throw new InvalidOperationException(
                        "The recovered profile requires explicit " +
                        "credential replacement before a password " +
                        "can be saved.");
                }

                if (!metadata.RequiresCredentialVerification &&
                    _credentialStore.IsAvailable)
                {
                    previousPassword =
                        _credentialStore.GetPassword(
                            metadata.CredentialID);

                    ValidateCredentialRevision(
                        profile,
                        previousPassword);
                }

                metadata.Username = profile.Username;
                metadata.DefaultSettings = profile.DefaultSettings;
                metadata.Notes = profile.Notes;
            }

            metadata.RevisionID = Guid.NewGuid();

            SaveProfileDocument(
                document,
                metadata,
                profile.Password);

            // Update the application-facing profile only
            // after successful persistence.
            profile.ID = metadata.ID;
            profile.CredentialID = metadata.CredentialID;
            profile.RevisionID = metadata.RevisionID;

            profile.OriginalSavedPassword =
                string.IsNullOrEmpty(profile.Password)
                    ? previousPassword
                    : profile.Password;
        }
    }

    /// <summary>
    /// Verifies that the profile metadata has not changed
    /// since the application-facing profile was retrieved.
    /// </summary>
    private static void ValidateProfileRevision(
        Profile profile,
        ProfileMetadata metadata)
    {
        if (profile.RevisionID == Guid.Empty ||
            profile.RevisionID != metadata.RevisionID)
        {
            throw new InvalidOperationException(
                "The stored profile has been modified since " +
                "it was loaded. Reload the profile before " +
                "attempting to save it.");
        }
    }

    /// <summary>
    /// Verifies that the saved credential has not changed
    /// since the application-facing profile was retrieved.
    /// </summary>
    private static void ValidateCredentialRevision(
        Profile profile,
        string? currentPassword)
    {
        if (!string.Equals(
                profile.OriginalSavedPassword,
                currentPassword,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "The saved profile credential has changed " +
                "since the profile was loaded. Reload the " +
                "profile before attempting to save it.");
        }
    }

    /// <summary>
    /// Verifies that an application-facing profile still represents
    /// the same permanently identified stored profile.
    /// </summary>
    private static void ValidateProfileIdentity(
        Profile profile,
        ProfileMetadata metadata)
    {
        if (profile.CredentialID == Guid.Empty)
        {
            throw new InvalidOperationException(
                "The profile does not have a permanent " +
                "credential identifier. Reload the profile " +
                "before attempting to save it.");
        }

        if (profile.CredentialID != metadata.CredentialID)
        {
            throw new InvalidOperationException(
                "The stored profile identity has changed. " +
                "Reload the profile before attempting to save it.");
        }
    }

    /// <summary>
    /// Validates an application-facing profile before persistence.
    /// </summary>
    private static void ValidateProfile(Profile profile)
    {
        if (profile.ID != -1 && profile.ID <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(profile),
                "The profile identifier is invalid.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(
            profile.Username);

        ArgumentNullException.ThrowIfNull(
            profile.Password);

        ArgumentNullException.ThrowIfNull(
            profile.DefaultSettings);

        ArgumentNullException.ThrowIfNull(
            profile.Notes);
    }

    /// <summary>
    /// Coordinates profile metadata persistence with secure
    /// credential storage.
    /// </summary>
    /// <remarks>
    /// If metadata persistence fails after a credential update,
    /// an attempt is made to restore the previous credential state.
    /// </remarks>
    private void SaveProfileDocument(
        ProfileStorageDocument document,
        ProfileMetadata metadata,
        string password)
    {
        if (string.IsNullOrEmpty(password))
        {
            // An empty password does not implicitly remove
            // an existing saved credential.
            _metadataStore.Save(document);

            return;
        }

        if (!_credentialStore.IsAvailable)
        {
            throw new PlatformNotSupportedException(
                "Secure credential storage is unavailable " +
                "on the current system.");
        }

        Guid credentialId = metadata.CredentialID;

        string? previousPassword =
            _credentialStore.GetPassword(credentialId);

        if (string.Equals(
                previousPassword,
                password,
                StringComparison.Ordinal))
        {
            // The credential has not changed.
            _metadataStore.Save(document);

            return;
        }

        _credentialStore.SetPassword(
            credentialId,
            password);

        try
        {
            _metadataStore.Save(document);
        }
        catch (Exception persistenceException)
        {
            try
            {
                if (previousPassword is null)
                {
                    _credentialStore.DeletePassword(
                        credentialId);
                }
                else
                {
                    _credentialStore.SetPassword(
                        credentialId,
                        previousPassword);
                }
            }
            catch (Exception recoveryException)
            {
                throw new AggregateException(
                    "Profile persistence failed and the " +
                    "previous credential state could not be restored.",
                    persistenceException,
                    recoveryException);
            }

            throw;
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// Retained for compatibility with existing profile consumers.
    /// Identity-aware deletion should be preferred when a loaded
    /// profile is available.
    /// </remarks>
    public void DeleteProfile(int id)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);

        lock (_syncRoot)
        {
            using IDisposable storageLock =
                ProfileStorageSynchronization.Acquire();

            ProfileStorageDocument document =
                _metadataStore.Load();

            ProfileMetadata? metadata =
                FindMetadata(document, id);

            if (metadata is null)
                return;

            DeleteProfileDocument(
                document,
                metadata);
        }
    }

    /// <summary>
    /// Deletes a previously loaded profile after verifying
    /// its permanent identity and revision.
    /// </summary>
    public void DeleteProfile(Profile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        DeleteProfile(
            profile.ID,
            profile.CredentialID,
            profile.RevisionID);
    }

    /// <summary>
    /// Deletes a profile after verifying its permanent
    /// identity and revision identifiers.
    /// </summary>
    public void DeleteProfile(
        int id,
        Guid credentialId,
        Guid revisionId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);

        lock (_syncRoot)
        {
            using IDisposable storageLock =
                ProfileStorageSynchronization.Acquire();

            ProfileStorageDocument document =
                _metadataStore.Load();

            ProfileMetadata metadata =
                FindMetadata(document, id)
                ?? throw new InvalidOperationException(
                    $"Profile {id} no longer exists.");

            Profile identity = new()
            {
                ID = id,
                CredentialID = credentialId,
                RevisionID = revisionId
            };

            ValidateProfileIdentity(
                identity,
                metadata);

            ValidateProfileRevision(
                identity,
                metadata);

            DeleteProfileDocument(
                document,
                metadata);
        }
    }

    /// <summary>
    /// Coordinates profile metadata deletion with secure
    /// credential removal.
    /// </summary>
    /// <remarks>
    /// The caller must hold the profile storage lock.
    ///
    /// If metadata persistence fails, an attempt is made
    /// to restore the previous credential state.
    /// </remarks>
    private void DeleteProfileDocument(
        ProfileStorageDocument document,
        ProfileMetadata metadata)
    {
        if (!_credentialStore.IsAvailable)
        {
            throw new PlatformNotSupportedException(
                "The profile cannot be deleted because " +
                "secure credential storage is unavailable.");
        }

        string? previousPassword =
            _credentialStore.GetPassword(
                metadata.CredentialID);

        document.Profiles.Remove(metadata);

        if (document.LastUsedProfileID == metadata.ID)
        {
            document.LastUsedProfileID = null;
        }

        if (previousPassword is not null)
        {
            _credentialStore.DeletePassword(
                metadata.CredentialID);
        }

        try
        {
            _metadataStore.Save(document);
        }
        catch (Exception persistenceException)
        {
            if (previousPassword is not null)
            {
                try
                {
                    _credentialStore.SetPassword(
                        metadata.CredentialID,
                        previousPassword);
                }
                catch (Exception recoveryException)
                {
                    throw new AggregateException(
                        "Profile deletion failed and the " +
                        "previous credential could not be restored.",
                        persistenceException,
                        recoveryException);
                }
            }

            throw;
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// Retained for compatibility with existing profile consumers.
    /// Identity-aware password updates should be preferred when
    /// a loaded profile is available.
    /// </remarks>
    public void SetPassword(
        int id,
        string password)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
        ArgumentNullException.ThrowIfNull(password);

        lock (_syncRoot)
        {
            using IDisposable storageLock =
                ProfileStorageSynchronization.Acquire();

            ProfileStorageDocument document =
                _metadataStore.Load();

            ProfileMetadata metadata =
                FindMetadata(document, id)
                ?? throw new InvalidOperationException(
                    $"Profile {id} does not exist.");

            ValidateCredentialUpdateAvailability(metadata);

            SetProfileCredential(
                metadata,
                password);
        }
    }

    /// <summary>
    /// Updates or removes the saved password associated
    /// with a previously loaded profile.
    /// </summary>
    /// <remarks>
    /// Validates the permanent profile identity, metadata
    /// revision and existing credential state before
    /// modifying secure credential storage.
    /// </remarks>
    public void SetPassword(
        Profile profile,
        string password)
    {
        ArgumentNullException.ThrowIfNull(profile);

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(
            profile.ID);

        ArgumentNullException.ThrowIfNull(password);

        lock (_syncRoot)
        {
            using IDisposable storageLock =
                ProfileStorageSynchronization.Acquire();

            ProfileStorageDocument document =
                _metadataStore.Load();

            ProfileMetadata metadata =
                FindMetadata(document, profile.ID)
                ?? throw new InvalidOperationException(
                    $"Profile {profile.ID} does not exist.");

            ValidateProfileIdentity(
                profile,
                metadata);

            ValidateProfileRevision(
                profile,
                metadata);

            ValidateCredentialUpdateAvailability(metadata);

            if (!string.Equals(
                    profile.Username,
                    metadata.Username,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "The profile username has changed. " +
                    "Reload the profile before updating " +
                    "its saved password.");
            }

            string? currentPassword =
                _credentialStore.GetPassword(
                    metadata.CredentialID);

            ValidateCredentialRevision(
                profile,
                currentPassword);

            SetProfileCredential(
                metadata,
                password);

            // Update the application-facing profile only
            // after successful credential persistence.
            profile.Password = password;

            profile.OriginalSavedPassword =
                password.Length == 0
                    ? null
                    : password;
        }
    }

    /// <summary>
    /// Verifies that an ordinary credential update is
    /// permitted for the specified profile.
    /// </summary>
    private void ValidateCredentialUpdateAvailability(
        ProfileMetadata metadata)
    {
        if (metadata.RequiresCredentialVerification)
        {
            throw new InvalidOperationException(
                "The recovered profile requires explicit " +
                "credential replacement.");
        }

        if (!_credentialStore.IsAvailable)
        {
            throw new PlatformNotSupportedException(
                "Secure credential storage is unavailable " +
                "on the current system.");
        }
    }

    /// <summary>
    /// Updates or removes the credential associated with
    /// the specified profile metadata.
    /// </summary>
    /// <remarks>
    /// The caller must hold the profile storage lock
    /// and complete the required validation.
    /// </remarks>
    private void SetProfileCredential(
        ProfileMetadata metadata,
        string password)
    {
        if (password.Length == 0)
        {
            _credentialStore.DeletePassword(
                metadata.CredentialID);

            return;
        }

        _credentialStore.SetPassword(
            metadata.CredentialID,
            password);
    }

    /// <summary>
    /// Explicitly replaces the saved credential associated
    /// with a recovered profile.
    /// </summary>
    /// <remarks>
    /// The credential restriction is removed only after
    /// successful credential and metadata persistence.
    ///
    /// This operation does not verify authentication
    /// with a remote wiki.
    /// </remarks>
    public void ReplaceRecoveredCredential(
        Profile profile,
        string password)
    {
        ArgumentNullException.ThrowIfNull(profile);

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(
            profile.ID);

        ArgumentException.ThrowIfNullOrEmpty(password);

        lock (_syncRoot)
        {
            using IDisposable storageLock =
                ProfileStorageSynchronization.Acquire();

            ProfileStorageDocument document =
                _metadataStore.Load();

            ProfileMetadata metadata =
                FindMetadata(document, profile.ID)
                ?? throw new InvalidOperationException(
                    $"Profile {profile.ID} does not exist.");

            ValidateProfileIdentity(profile, metadata);

            ValidateProfileRevision(profile, metadata);

            if (!string.Equals(
                profile.Username,
                metadata.Username,
                StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "The profile username has changed. " +
                    "Reload the profile before replacing " +
                    "its saved credential.");
            }

            if (!metadata.RequiresCredentialVerification)
            {
                throw new InvalidOperationException(
                    "The profile does not require " +
                    "credential replacement.");
            }

            if (!_credentialStore.IsAvailable)
            {
                throw new PlatformNotSupportedException(
                    "Secure credential storage is unavailable " +
                    "on the current system.");
            }

            metadata.RequiresCredentialVerification = false;

            metadata.RevisionID = Guid.NewGuid();

            SaveProfileDocument(
                document,
                metadata,
                password);

            // Update the application-facing profile only
            // after successful persistence.
            profile.RevisionID = metadata.RevisionID;

            profile.Password = password;

            profile.OriginalSavedPassword = password;
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// Retained for compatibility with existing profile consumers.
    /// The persistent document stores the numeric profile identifier
    /// rather than the username.
    /// </remarks>
    public string LastUsedAccount
    {
        get
        {
            lock (_syncRoot)
            {
                using IDisposable storageLock =
                    ProfileStorageSynchronization.Acquire();

                ProfileStorageDocument document =
                    _metadataStore.Load();

                if (document.LastUsedProfileID is not int id)
                    return string.Empty;

                return FindMetadata(document, id)?.Username
                    ?? string.Empty;
            }
        }

        set
        {
            lock (_syncRoot)
            {
                using IDisposable storageLock =
                    ProfileStorageSynchronization.Acquire();

                ProfileStorageDocument document =
                    _metadataStore.Load();

                int? profileId = null;

                if (!string.IsNullOrWhiteSpace(value))
                {
                    ProfileMetadata? metadata =
                        document.Profiles.FirstOrDefault(
                            profile => string.Equals(
                                profile.Username,
                                value,
                                StringComparison.Ordinal));

                    profileId = metadata?.ID;
                }

                SaveLastUsedProfileID(
                    document,
                    profileId);
            }
        }
    }

    /// <summary>
    /// Gets the identifier of the last-used profile.
    /// </summary>
    /// <returns>
    /// The last-used profile identifier, or
    /// <see langword="null"/> if no profile is recorded.
    /// </returns>
    public int? GetLastUsedProfileID()
    {
        lock (_syncRoot)
        {
            using IDisposable storageLock =
                ProfileStorageSynchronization.Acquire();
            return _metadataStore.Load().LastUsedProfileID;
        }
    }

    /// <summary>
    /// Sets the identifier of the last-used profile.
    /// </summary>
    /// <param name="id">
    /// The profile identifier, or <see langword="null"/>
    /// to clear the last-used profile reference.
    /// </param>
    public void SetLastUsedProfileID(int? id)
    {
        if (id.HasValue && id.Value <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(id));
        }

        lock (_syncRoot)
        {
            using IDisposable storageLock =
                ProfileStorageSynchronization.Acquire();

            ProfileStorageDocument document =
                _metadataStore.Load();

            if (id.HasValue &&
                FindMetadata(document, id.Value) is null)
            {
                throw new InvalidOperationException(
                    $"Profile {id.Value} does not exist.");
            }

            SaveLastUsedProfileID(
                document,
                id);
        }
    }

    /// <summary>
    /// Persists a changed last-used profile reference.
    /// </summary>
    /// <remarks>
    /// Unchanged references do not require rewriting
    /// the profile metadata document.
    /// </remarks>
    private void SaveLastUsedProfileID(
        ProfileStorageDocument document,
        int? id)
    {
        if (document.LastUsedProfileID == id)
            return;

        document.LastUsedProfileID = id;

        _metadataStore.Save(document);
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
        ProfileMetadata metadata)
    {
        string? savedPassword =
            !metadata.RequiresCredentialVerification &&
            _credentialStore.IsAvailable
                ? _credentialStore.GetPassword(
                    metadata.CredentialID)
                : null;

        return new Profile
        {
            ID = metadata.ID,

            CredentialID = metadata.CredentialID,

            RevisionID = metadata.RevisionID,

            Username = metadata.Username,

            Password = savedPassword ?? string.Empty,

            OriginalSavedPassword = savedPassword,

            DefaultSettings = metadata.DefaultSettings,

            Notes = metadata.Notes
        };
    }

    /// <summary>
    /// Retrieves the password associated with profile metadata.
    /// </summary>
    private string ReadPassword(
        ProfileMetadata metadata)
    {
        if (metadata.RequiresCredentialVerification ||
            !_credentialStore.IsAvailable)
        {
            return string.Empty;
        }

        return _credentialStore.GetPassword(
            metadata.CredentialID)
            ?? string.Empty;
    }
}