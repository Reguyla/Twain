namespace Twain.Core.Profiles;

/// <summary>
/// Provides shared synchronization for profile storage
/// operations within the current application process.
/// </summary>
/// <remarks>
/// All profile storage providers within the same process
/// use this synchronization object to coordinate metadata
/// and credential operations.
///
/// Cross-process synchronization is handled separately.
/// </remarks>
internal static class ProfileStorageSynchronization
{
    internal static object SyncRoot { get; } = new();
}