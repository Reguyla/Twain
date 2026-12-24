using System.Threading;

namespace Twain.Core.Profiles;

/// <summary>
/// Coordinates profile storage operations within and
/// across cooperating application processes.
/// </summary>
internal static class ProfileStorageSynchronization
{
    private const string MutexName =
        "Twain.ProfileStorage.v1";

    private static readonly TimeSpan AcquisitionTimeout =
        TimeSpan.FromSeconds(15);

    private static readonly Mutex StorageMutex =
        new(false, MutexName);

    /// <summary>
    /// Provides shared synchronization within the
    /// current application process.
    /// </summary>
    internal static object SyncRoot { get; } = new();

    /// <summary>
    /// Acquires exclusive access to profile storage
    /// across cooperating application processes.
    /// </summary>
    internal static IDisposable Acquire()
    {
        bool acquired;

        try
        {
            acquired = StorageMutex.WaitOne(
                AcquisitionTimeout);
        }
        catch (AbandonedMutexException exception)
        {
            // Ownership is granted when an abandoned
            // mutex is encountered. Release it before
            // reporting the interrupted operation.
            StorageMutex.ReleaseMutex();

            throw new InvalidOperationException(
                "A previous profile storage operation " +
                "was interrupted. Profile storage may " +
                "require recovery.",
                exception);
        }

        if (!acquired)
        {
            throw new TimeoutException(
                "Timed out waiting for exclusive access " +
                "to Twain profile storage.");
        }

        return new MutexLease();
    }

    /// <summary>
    /// Releases ownership of the storage mutex when
    /// the protected operation completes.
    /// </summary>
    private sealed class MutexLease : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
                return;

            StorageMutex.ReleaseMutex();

            _disposed = true;
        }
    }
}