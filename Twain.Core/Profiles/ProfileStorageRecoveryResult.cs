namespace Twain.Core.Profiles;

/// <summary>
/// Describes the result of restoring profile metadata
/// from a backup file.
/// </summary>
public sealed record ProfileStorageRecoveryResult(
    int RestoredProfileCount,
    string? PreservedPrimaryFilePath);