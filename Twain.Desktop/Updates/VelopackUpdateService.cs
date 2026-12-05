using Twain.Core.Updates;
using Velopack;
using Velopack.Sources;

namespace Twain.Desktop.Updates;

/// <summary>
/// Provides Twain application update operations using Velopack,
/// with GitHub Releases as the default update source and optional
/// local package support for development and release testing.
/// </summary>
internal sealed class VelopackUpdateService : IUpdateService
{
    private const string RepositoryUrl =
        "https://github.com/Reguyla/Twain";

    private const string UpdateSourceEnvironmentVariable =
        "TWAIN_UPDATE_SOURCE";

    private readonly Lazy<UpdateManager> _updateManager =
        new(CreateUpdateManager);

    private UpdateManager UpdateManager =>
        _updateManager.Value;

    private UpdateInfo? _availableUpdate;

    /// <summary>
    /// Creates the Velopack update manager using GitHub Releases
    /// or an explicitly configured local update directory.
    /// </summary>
    /// <remarks>
    /// Initialization is deferred until an update operation is requested
    /// so update configuration errors do not prevent Twain from starting.
    /// </remarks>
    private static UpdateManager CreateUpdateManager()
    {
        string? localSource = Environment.GetEnvironmentVariable(
            UpdateSourceEnvironmentVariable);

        if (!string.IsNullOrWhiteSpace(localSource))
        {
            if (!Path.IsPathFullyQualified(localSource) ||
                localSource.StartsWith(@"\\") ||
                !Directory.Exists(localSource))
            {
                throw new InvalidOperationException(
                    "The configured Twain update source must be " +
                    "an existing local directory.");
            }

            // Verify that the update directory is on a local fixed drive.
            var directory = new DirectoryInfo(localSource);

            var drive = new DriveInfo(directory.Root.FullName);

            if (drive.DriveType != DriveType.Fixed)
            {
                throw new InvalidOperationException(
                    "The configured Twain update source must be " +
                    "located on a local fixed drive.");
            }

            return new UpdateManager(
                new SimpleFileSource(directory));
        }

        // Use GitHub Releases for normal production updates.
        var source = new GithubSource(
            RepositoryUrl,
            null,
            false);

        return new UpdateManager(source);
    }

    /// <inheritdoc />
    public async Task<UpdateCheckResult?> CheckForUpdatesAsync(
        CancellationToken cancellationToken = default)
    {
        _availableUpdate =
            await UpdateManager.CheckForUpdatesAsync();

        if (_availableUpdate == null)
        {
            return null;
        }

        return new UpdateCheckResult(
            new Version(_availableUpdate.TargetFullRelease.Version.ToString()),
            _availableUpdate.TargetFullRelease.NotesMarkdown);
    }

    /// <inheritdoc />
    public async Task DownloadUpdateAsync(
        CancellationToken cancellationToken = default)
    {
        if (_availableUpdate == null)
        {
            throw new InvalidOperationException(
                "No update is available to download. Check for updates first.");
        }

        await UpdateManager.DownloadUpdatesAsync(_availableUpdate);
    }

    /// <inheritdoc />
    public void ApplyUpdateAndRestart()
    {
        if (_availableUpdate == null)
        {
            throw new InvalidOperationException(
                "No update is available to apply. Check for updates first.");
        }

        UpdateManager.ApplyUpdatesAndRestart(_availableUpdate);
    }
}