using System.Text.Json;

namespace Twain.Core.Profiles;

/// <summary>
/// Provides JSON-based persistence for non-secret profile metadata.
/// </summary>
/// <remarks>
/// Authentication credentials must be stored separately.
/// </remarks>
public sealed class JsonProfileMetadataStore
    : IProfileMetadataStore
{
    private readonly string _filePath;
    private readonly string _backupFilePath;

    private static readonly object _syncRoot =
        ProfileStorageSynchronization.SyncRoot;

    private static readonly JsonSerializerOptions SerializerOptions =
        new()
        {
            WriteIndented = true
        };

    /// <summary>
    /// Initializes a profile metadata store using the default
    /// application storage paths.
    /// </summary>
    public JsonProfileMetadataStore()
        : this(
            ApplicationPaths.ProfilesFile,
            ApplicationPaths.ProfilesBackupFile)
    {
    }

    /// <summary>
    /// Initializes a profile metadata store using the specified paths.
    /// </summary>
    /// <param name="filePath">
    /// The primary profile metadata file.
    /// </param>
    /// <param name="backupFilePath">
    /// The profile metadata recovery backup.
    /// </param>
    public JsonProfileMetadataStore(
        string filePath,
        string backupFilePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(backupFilePath);

        _filePath = Path.GetFullPath(filePath);
        _backupFilePath = Path.GetFullPath(backupFilePath);

        if (string.Equals(
                _filePath,
                _backupFilePath,
                OperatingSystem.IsWindows()
                    ? StringComparison.OrdinalIgnoreCase
                    : StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "The primary and backup paths must be different.",
                nameof(backupFilePath));
        }
    }

    /// <summary>
    /// Inspects the primary and backup profile metadata files
    /// without modifying either file.
    /// </summary>
    public ProfileStorageHealth InspectStorage()
    {
        lock (_syncRoot)
        {
            using IDisposable storageLock =
                ProfileStorageSynchronization.Acquire();

            return new ProfileStorageHealth(
                InspectFile(_filePath),
                InspectFile(_backupFilePath));
        }
    }

    /// <summary>
    /// Explicitly restores profile metadata from a valid backup
    /// when the primary storage file is missing or invalid.
    /// </summary>
    /// <remarks>
    /// The original backup is preserved. If an invalid primary
    /// file exists, it is retained separately for investigation.
    /// Restored profiles receive new revision identifiers.
    /// </remarks>
    public ProfileStorageRecoveryResult RestoreFromBackup()
    {
        lock (_syncRoot)
        {
            using IDisposable storageLock =
                ProfileStorageSynchronization.Acquire();

            ProfileStorageHealth health = new(
                InspectFile(_filePath),
                InspectFile(_backupFilePath));

            if (!health.CanRecoverFromBackup)
            {
                throw new InvalidOperationException(
                    "Profile storage cannot be restored from " +
                    "the available backup.");
            }

            ProfileStorageDocument document =
                ReadDocument(_backupFilePath);

            foreach (ProfileMetadata profile in document.Profiles)
            {
                profile.RevisionID = Guid.NewGuid();

                profile.RequiresCredentialVerification = true;
            }

            ValidateDocument(document);

            string directory =
                Path.GetDirectoryName(_filePath)!;

            Directory.CreateDirectory(directory);

            string temporaryFilePath = Path.Combine(
                directory,
                $"{Path.GetFileName(_filePath)}." +
                $"{Guid.NewGuid():N}.recovery.tmp");

            string? preservedPrimaryFilePath = null;

            try
            {
                using (FileStream stream = new(
                    temporaryFilePath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None))
                {
                    JsonSerializer.Serialize(
                        stream,
                        document,
                        SerializerOptions);

                    stream.Flush(flushToDisk: true);
                }

                if (health.PrimaryStatus ==
                    ProfileStorageFileStatus.Invalid)
                {
                    preservedPrimaryFilePath =
                        CreatePreservedPrimaryFilePath();

                    File.Replace(
                        temporaryFilePath,
                        _filePath,
                        preservedPrimaryFilePath);
                }
                else
                {
                    File.Move(
                        temporaryFilePath,
                        _filePath);
                }

                return new ProfileStorageRecoveryResult(
                    document.Profiles.Count,
                    preservedPrimaryFilePath);
            }
            finally
            {
                try
                {
                    File.Delete(temporaryFilePath);
                }
                catch (IOException)
                {
                    // Best-effort temporary file cleanup.
                }
                catch (UnauthorizedAccessException)
                {
                    // Best-effort temporary file cleanup.
                }
            }
        }
    }

    /// <summary>
    /// Creates a read-only preview of the profiles and
    /// credential availability in a recoverable backup.
    /// </summary>
    /// <remarks>
    /// The preview represents the storage state at the
    /// time of inspection. Restoration must independently
    /// revalidate the backup before making changes.
    /// </remarks>
    public ProfileStorageRecoveryPreview PreviewRecovery(
        ICredentialStore credentialStore)
    {
        ArgumentNullException.ThrowIfNull(
            credentialStore);

        lock (_syncRoot)
        {
            using IDisposable storageLock =
                ProfileStorageSynchronization.Acquire();

            ProfileStorageHealth health = new(
                InspectFile(_filePath),
                InspectFile(_backupFilePath));

            if (!health.CanRecoverFromBackup)
            {
                throw new InvalidOperationException(
                    "Profile storage cannot be restored from " +
                    "the available backup.");
            }

            ProfileStorageDocument document =
                ReadDocument(_backupFilePath);

            ProfileCredentialInspector inspector =
                new(credentialStore);

            IReadOnlyList<ProfileCredentialAssessment>
                assessments = inspector.InspectAll(document);

            return new ProfileStorageRecoveryPreview(
                health,
                assessments,
                document.LastUsedProfileID,
                document.HighestAllocatedProfileID);
        }
    }

    /// <summary>
    /// Generates a unique path for preserving a damaged
    /// primary profile metadata file.
    /// </summary>
    private string CreatePreservedPrimaryFilePath()
    {
        return $"{_filePath}.corrupt-" +
               $"{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}-" +
               $"{Guid.NewGuid():N}";
    }

    /// <summary>
    /// Determines whether a profile metadata file exists,
    /// is accessible, uses a supported schema, and contains
    /// valid metadata.
    /// </summary>
    private static ProfileStorageFileStatus InspectFile(
        string filePath)
    {
        try
        {
            using FileStream stream =
                File.OpenRead(filePath);

            using JsonDocument json =
                JsonDocument.Parse(stream);

            if (json.RootElement.ValueKind !=
                JsonValueKind.Object)
            {
                return ProfileStorageFileStatus.Invalid;
            }

            if (!json.RootElement.TryGetProperty(
                    nameof(ProfileStorageDocument.SchemaVersion),
                    out JsonElement schemaElement))
            {
                return ProfileStorageFileStatus.Invalid;
            }

            if (schemaElement.ValueKind !=
                    JsonValueKind.Number ||
                !schemaElement.TryGetInt32(
                    out int schemaVersion) ||
                schemaVersion <= 0)
            {
                return ProfileStorageFileStatus.Invalid;
            }

            if (schemaVersion !=
                ProfileStorageDocument.CurrentSchemaVersion)
            {
                return ProfileStorageFileStatus.UnsupportedSchema;
            }

            ProfileStorageDocument? document =
                json.RootElement
                    .Deserialize<ProfileStorageDocument>(
                        SerializerOptions);

            if (document is null)
            {
                return ProfileStorageFileStatus.Invalid;
            }

            ValidateDocument(document);

            return ProfileStorageFileStatus.Valid;
        }
        catch (FileNotFoundException)
        {
            return ProfileStorageFileStatus.Missing;
        }
        catch (DirectoryNotFoundException)
        {
            return ProfileStorageFileStatus.Missing;
        }
        catch (JsonException)
        {
            return ProfileStorageFileStatus.Invalid;
        }
        catch (InvalidDataException)
        {
            return ProfileStorageFileStatus.Invalid;
        }
        catch (UnauthorizedAccessException)
        {
            return ProfileStorageFileStatus.Inaccessible;
        }
        catch (IOException)
        {
            return ProfileStorageFileStatus.Inaccessible;
        }
    }

    /// <summary>
    /// Loads the persistent profile metadata document.
    /// </summary>
    /// <remarks>
    /// An empty document is returned only when neither the primary
    /// file nor its recovery backup exists.
    ///
    /// Invalid or unreadable documents are not silently replaced.
    /// </remarks>
    public ProfileStorageDocument Load()
    {
        lock (_syncRoot)
        {
            using IDisposable storageLock =
                ProfileStorageSynchronization.Acquire();

            if (!File.Exists(_filePath))
            {
                if (File.Exists(_backupFilePath))
                {
                    throw new InvalidDataException(
                        "The primary profile file is missing, but " +
                        "a recovery backup exists.");
                }

                return CreateEmptyDocument();
            }

            return ReadDocument(_filePath);
        }
    }

    /// <summary>
    /// Saves the supplied profile metadata document.
    /// </summary>
    /// <remarks>
    /// The document is written to a temporary file before replacing
    /// the existing file. The previous document is retained as
    /// a recovery backup.
    ///
    /// Existing backups with unsupported schemas or inaccessible
    /// contents are not overwritten.
    /// </remarks>
    public void Save(ProfileStorageDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        lock (_syncRoot)
        {
            using IDisposable storageLock =
                ProfileStorageSynchronization.Acquire();

            ValidateDocument(document);

            bool primaryExists = File.Exists(_filePath);

            if (primaryExists)
            {
                // Do not overwrite an invalid or unsupported
                // existing profile document.
                ReadDocument(_filePath);
            }

            ProfileStorageFileStatus backupStatus =
                InspectFile(_backupFilePath);

            // An unsupported backup may contain valid metadata
            // created by a different version of Twain.
            if (backupStatus ==
                ProfileStorageFileStatus.UnsupportedSchema)
            {
                throw new InvalidDataException(
                    "The profile recovery backup uses an " +
                    "unsupported schema version and cannot " +
                    "be safely overwritten.");
            }

            // Do not replace a backup that could not be inspected.
            if (backupStatus ==
                ProfileStorageFileStatus.Inaccessible)
            {
                throw new IOException(
                    "The profile recovery backup could not " +
                    "be accessed and cannot be safely overwritten.");
            }

            // Never initialize new storage when a recovery
            // backup already exists.
            if (!primaryExists &&
                backupStatus != ProfileStorageFileStatus.Missing)
            {
                throw new InvalidDataException(
                    "The primary profile file is missing, but " +
                    "a recovery backup exists.");
            }

            string directory =
                Path.GetDirectoryName(_filePath)!;

            Directory.CreateDirectory(directory);

            string temporaryFilePath = Path.Combine(
                directory,
                $"{Path.GetFileName(_filePath)}.{Guid.NewGuid():N}.tmp");

            try
            {
                using (FileStream stream = new(
                    temporaryFilePath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None))
                {
                    JsonSerializer.Serialize(
                        stream,
                        document,
                        SerializerOptions);

                    stream.Flush(flushToDisk: true);
                }

                if (primaryExists)
                {
                    string backupDirectory =
                        Path.GetDirectoryName(_backupFilePath)!;

                    Directory.CreateDirectory(backupDirectory);

                    File.Replace(
                        temporaryFilePath,
                        _filePath,
                        _backupFilePath);
                }
                else
                {
                    File.Move(
                        temporaryFilePath,
                        _filePath);
                }
            }
            finally
            {
                try
                {
                    File.Delete(temporaryFilePath);
                }
                catch (IOException)
                {
                    // Temporary file cleanup must not hide
                    // the original persistence failure.
                }
                catch (UnauthorizedAccessException)
                {
                    // Temporary file cleanup is best effort.
                }
            }
        }
    }

    /// <summary>
    /// Loads and validates a profile metadata document.
    /// </summary>
    private static ProfileStorageDocument ReadDocument(
        string filePath)
    {
        using FileStream stream = File.OpenRead(filePath);

        ProfileStorageDocument document =
            JsonSerializer.Deserialize<ProfileStorageDocument>(
                stream,
                SerializerOptions)
            ?? throw new InvalidDataException(
                "The profile metadata document is empty.");

        ValidateDocument(document);

        return document;
    }

    /// <summary>
    /// Creates an empty document using the current schema version.
    /// </summary>
    private static ProfileStorageDocument CreateEmptyDocument() =>
        new()
        {
            SchemaVersion =
                ProfileStorageDocument.CurrentSchemaVersion
        };

    /// <summary>
    /// Validates the schema and profile metadata.
    /// </summary>
    private static void ValidateDocument(
        ProfileStorageDocument document)
    {
        if (document.SchemaVersion !=
            ProfileStorageDocument.CurrentSchemaVersion)
        {
            throw new InvalidDataException(
                $"Unsupported profile storage schema version: " +
                $"{document.SchemaVersion}.");
        }

        if (document.HighestAllocatedProfileID < 0)
        {
            throw new InvalidDataException(
                "The highest allocated profile identifier is invalid.");
        }

        if (document.Profiles is null)
        {
            throw new InvalidDataException(
                "The profile collection is missing.");
        }

        HashSet<int> profileIds = new();
        HashSet<Guid> credentialIds = new();
        HashSet<Guid> revisionIds = new();

        foreach (ProfileMetadata profile in document.Profiles)
        {
            if (profile is null)
            {
                throw new InvalidDataException(
                    "The profile collection contains an invalid entry.");
            }

            if (profile.ID <= 0)
            {
                throw new InvalidDataException(
                    "A profile has an invalid identifier.");
            }

            if (!profileIds.Add(profile.ID))
            {
                throw new InvalidDataException(
                    $"Duplicate profile identifier: {profile.ID}.");
            }

            if (profile.CredentialID == Guid.Empty)
            {
                throw new InvalidDataException(
                    $"Profile {profile.ID} has no valid credential identifier.");
            }

            if (!credentialIds.Add(profile.CredentialID))
            {
                throw new InvalidDataException(
                    "Multiple profiles share the same credential identifier.");
            }

            if (profile.RevisionID == Guid.Empty)
            {
                throw new InvalidDataException(
                    $"Profile {profile.ID} has an invalid revision identifier.");
            }

            if (!revisionIds.Add(profile.RevisionID))
            {
                throw new InvalidDataException(
                    $"Profile {profile.ID} has a duplicate revision identifier.");
            }

            if (string.IsNullOrWhiteSpace(profile.Username))
            {
                throw new InvalidDataException(
                    $"Profile {profile.ID} has no username.");
            }

            if (profile.DefaultSettings is null ||
                profile.Notes is null)
            {
                throw new InvalidDataException(
                    $"Profile {profile.ID} contains invalid metadata.");
            }
        }

        if (document.LastUsedProfileID is int lastUsedProfileId &&
            !profileIds.Contains(lastUsedProfileId))
        {
            throw new InvalidDataException(
                "The last-used profile identifier does not " +
                "reference an existing profile.");
        }
    }
}