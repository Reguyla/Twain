namespace Twain.Core.Profiles;

/// <summary>
/// Describes the current condition of the primary and backup
/// profile metadata files.
/// </summary>
public sealed record ProfileStorageHealth(
    ProfileStorageFileStatus PrimaryStatus,
    ProfileStorageFileStatus BackupStatus)
{
    /// <summary>
    /// Indicates whether neither storage file exists.
    /// </summary>
    public bool IsUninitialized =>
        PrimaryStatus == ProfileStorageFileStatus.Missing &&
        BackupStatus == ProfileStorageFileStatus.Missing;

    /// <summary>
    /// Indicates whether the primary storage file is valid.
    /// </summary>
    public bool IsPrimaryValid =>
        PrimaryStatus == ProfileStorageFileStatus.Valid;

    /// <summary>
    /// Indicates whether the backup storage file is valid.
    /// </summary>
    public bool IsBackupValid =>
        BackupStatus == ProfileStorageFileStatus.Valid;

    /// <summary>
    /// Indicates whether the primary file is missing or invalid
    /// and a valid backup is available for recovery.
    /// </summary>
    public bool CanRecoverFromBackup =>
        (PrimaryStatus == ProfileStorageFileStatus.Missing ||
         PrimaryStatus == ProfileStorageFileStatus.Invalid) &&
        IsBackupValid;

    /// <summary>
    /// Indicates whether the primary storage file requires attention.
    /// </summary>
    public bool RequiresAttention =>
        !IsUninitialized && !IsPrimaryValid;

    /// <summary>
    /// Indicates whether either storage file is inaccessible.
    /// </summary>
    public bool HasAccessProblem =>
        PrimaryStatus == ProfileStorageFileStatus.Inaccessible ||
        BackupStatus == ProfileStorageFileStatus.Inaccessible;

    /// <summary>
    /// Indicates whether either storage file uses an
    /// unsupported schema version.
    /// </summary>
    public bool HasUnsupportedSchema =>
        PrimaryStatus ==
            ProfileStorageFileStatus.UnsupportedSchema ||
        BackupStatus ==
            ProfileStorageFileStatus.UnsupportedSchema;
}