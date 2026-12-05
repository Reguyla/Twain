using NUnit.Framework;
using Twain.Core.Updates;
using Twain.UI.Shell;

namespace Twain.Tests.Updates;

/// <summary>
/// Tests the application update workflow without downloading
/// packages or restarting Twain.
/// </summary>
[TestFixture]
[NonParallelizable]
[Apartment(ApartmentState.STA)]
public sealed class UpdateWorkflowTests
{
    /// <summary>
    /// Verifies that update checking reports an unavailable
    /// update service.
    /// </summary>
    [Test]
    public async Task CheckForUpdates_WithoutService_ReportsUnavailable()
    {
        var viewModel = new ShellViewModel();

        await viewModel.CheckForUpdatesCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(
                viewModel.IsUpdateAvailable,
                Is.False);

            Assert.That(
                viewModel.IsUpdateInProgress,
                Is.False);

            Assert.That(
                viewModel.UpdateStatusMessage,
                Does.Contain("not available"));

            Assert.That(
                viewModel.InstallUpdateCommand.CanExecute(null),
                Is.False);
        });
    }

    /// <summary>
    /// Verifies that Twain correctly reports when no newer
    /// application release is available.
    /// </summary>
    [Test]
    public async Task CheckForUpdates_NoUpdate_ReportsUpToDate()
    {
        var service = new TestUpdateService();

        var viewModel = new ShellViewModel(
            updateService: service);

        await viewModel.CheckForUpdatesCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(
                service.CheckCallCount,
                Is.EqualTo(1));

            Assert.That(
                viewModel.IsUpdateAvailable,
                Is.False);

            Assert.That(
                viewModel.IsUpdateInProgress,
                Is.False);

            Assert.That(
                viewModel.UpdateStatusMessage,
                Is.EqualTo("Twain is up to date."));

            Assert.That(
                viewModel.InstallUpdateCommand.CanExecute(null),
                Is.False);
        });
    }

    /// <summary>
    /// Verifies that discovering a newer release enables
    /// the installation command.
    /// </summary>
    [Test]
    public async Task CheckForUpdates_UpdateAvailable_EnablesInstallation()
    {
        var service = new TestUpdateService
        {
            AvailableUpdate = new UpdateCheckResult(
                new Version(3, 0, 4),
                "Test release notes.")
        };

        var viewModel = new ShellViewModel(
            updateService: service);

        await viewModel.CheckForUpdatesCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(
                service.CheckCallCount,
                Is.EqualTo(1));

            Assert.That(
                viewModel.IsUpdateAvailable,
                Is.True);

            Assert.That(
                viewModel.IsUpdateInProgress,
                Is.False);

            Assert.That(
                viewModel.UpdateStatusMessage,
                Does.Contain("3.0.4"));

            Assert.That(
                viewModel.InstallUpdateCommand.CanExecute(null),
                Is.True);
        });
    }

    /// <summary>
    /// Verifies that an update discovery failure restores
    /// the update command state and reports the error.
    /// </summary>
    [Test]
    public async Task CheckForUpdates_ServiceFailure_RestoresCommandState()
    {
        var service = new TestUpdateService
        {
            CheckException = new InvalidOperationException(
                "Simulated update check failure.")
        };

        var viewModel = new ShellViewModel(
            updateService: service);

        await viewModel.CheckForUpdatesCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(
                service.CheckCallCount,
                Is.EqualTo(1));

            Assert.That(
                viewModel.IsUpdateAvailable,
                Is.False);

            Assert.That(
                viewModel.IsUpdateInProgress,
                Is.False);

            Assert.That(
                viewModel.UpdateStatusMessage,
                Does.Contain("Simulated update check failure."));

            Assert.That(
                viewModel.CheckForUpdatesCommand.CanExecute(null),
                Is.True);

            Assert.That(
                viewModel.InstallUpdateCommand.CanExecute(null),
                Is.False);
        });
    }

    /// <summary>
    /// Verifies that installation cannot proceed when no update
    /// is available.
    /// </summary>
    [Test]
    public async Task InstallUpdate_NoAvailableUpdate_DoesNotInstall()
    {
        var service = new TestUpdateService();

        var viewModel = new ShellViewModel(
            updateService: service);

        await viewModel.InstallUpdateCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(
                service.DownloadCallCount,
                Is.Zero);

            Assert.That(
                service.ApplyCallCount,
                Is.Zero);

            Assert.That(
                viewModel.IsUpdateInProgress,
                Is.False);

            Assert.That(
                viewModel.InstallUpdateCommand.CanExecute(null),
                Is.False);
        });
    }

    /// <summary>
    /// Verifies that installation cannot proceed without an
    /// available restart confirmation callback.
    /// </summary>
    [Test]
    public async Task InstallUpdate_NoConfirmationCallback_BlocksInstallation()
    {
        var service = new TestUpdateService
        {
            AvailableUpdate = new UpdateCheckResult(
                new Version(3, 0, 4),
                "Test release notes.")
        };

        var viewModel = new ShellViewModel(
            updateService: service);

        await viewModel.CheckForUpdatesCommand.ExecuteAsync(null);
        await viewModel.InstallUpdateCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(
                service.DownloadCallCount,
                Is.Zero);

            Assert.That(
                service.ApplyCallCount,
                Is.Zero);

            Assert.That(
                viewModel.IsUpdateAvailable,
                Is.True);

            Assert.That(
                viewModel.IsUpdateInProgress,
                Is.False);

            Assert.That(
                viewModel.UpdateStatusMessage,
                Does.Contain("confirmation is unavailable"));

            Assert.That(
                viewModel.InstallUpdateCommand.CanExecute(null),
                Is.True);
        });
    }

    /// <summary>
    /// Verifies that cancelling the restart confirmation prevents
    /// downloading and installing the available update.
    /// </summary>
    [Test]
    public async Task InstallUpdate_UserCancels_DoesNotInstall()
    {
        var service = new TestUpdateService
        {
            AvailableUpdate = new UpdateCheckResult(
                new Version(3, 0, 4),
                "Test release notes.")
        };

        var viewModel = new ShellViewModel(
            updateService: service);

        int confirmationCallCount = 0;

        viewModel.ConfirmUpdateRestartRequested = () =>
        {
            confirmationCallCount++;

            return Task.FromResult(false);
        };

        await viewModel.CheckForUpdatesCommand.ExecuteAsync(null);
        await viewModel.InstallUpdateCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(
                confirmationCallCount,
                Is.EqualTo(1));

            Assert.That(
                service.DownloadCallCount,
                Is.Zero);

            Assert.That(
                service.ApplyCallCount,
                Is.Zero);

            Assert.That(
                viewModel.IsUpdateAvailable,
                Is.True);

            Assert.That(
                viewModel.IsUpdateInProgress,
                Is.False);

            Assert.That(
                viewModel.UpdateStatusMessage,
                Is.EqualTo("Update installation cancelled."));

            Assert.That(
                viewModel.InstallUpdateCommand.CanExecute(null),
                Is.True);
        });
    }

    /// <summary>
    /// Verifies that confirming an available update downloads
    /// and applies the update.
    /// </summary>
    [Test]
    public async Task InstallUpdate_UserConfirms_DownloadsAndAppliesUpdate()
    {
        var service = new TestUpdateService
        {
            AvailableUpdate = new UpdateCheckResult(
                new Version(3, 0, 4),
                "Test release notes.")
        };

        var viewModel = new ShellViewModel(
            updateService: service);

        int confirmationCallCount = 0;

        viewModel.ConfirmUpdateRestartRequested = () =>
        {
            confirmationCallCount++;

            return Task.FromResult(true);
        };

        await viewModel.CheckForUpdatesCommand.ExecuteAsync(null);
        await viewModel.InstallUpdateCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(
                confirmationCallCount,
                Is.EqualTo(1));

            Assert.That(
                service.DownloadCallCount,
                Is.EqualTo(1));

            Assert.That(
                service.ApplyCallCount,
                Is.EqualTo(1));

            Assert.That(
                viewModel.IsUpdateAvailable,
                Is.False);

            Assert.That(
                viewModel.IsUpdateInProgress,
                Is.False);

            Assert.That(
                viewModel.UpdateStatusMessage,
                Is.EqualTo("Installing update..."));

            Assert.That(
                viewModel.InstallUpdateCommand.CanExecute(null),
                Is.False);
        });
    }

    /// <summary>
    /// Verifies that an update cannot interrupt article processing.
    /// </summary>
    [Test]
    public async Task InstallUpdate_ArticleProcessingActive_BlocksInstallation()
    {
        var service = new TestUpdateService
        {
            AvailableUpdate = new UpdateCheckResult(
                new Version(3, 0, 4),
                "Test release notes.")
        };

        var viewModel = new ShellViewModel(
            updateService: service);

        int confirmationCallCount = 0;

        viewModel.ConfirmUpdateRestartRequested = () =>
        {
            confirmationCallCount++;

            return Task.FromResult(true);
        };

        await viewModel.CheckForUpdatesCommand.ExecuteAsync(null);

        viewModel.Workspace.Options.IsProcessing = true;

        try
        {
            await viewModel.InstallUpdateCommand.ExecuteAsync(null);

            Assert.Multiple(() =>
            {
                Assert.That(confirmationCallCount, Is.Zero);
                Assert.That(service.DownloadCallCount, Is.Zero);
                Assert.That(service.ApplyCallCount, Is.Zero);
                Assert.That(viewModel.IsUpdateAvailable, Is.True);
                Assert.That(viewModel.IsUpdateInProgress, Is.False);

                Assert.That(
                    viewModel.UpdateStatusMessage,
                    Does.Contain("Stop article processing"));
            });
        }
        finally
        {
            viewModel.Workspace.Options.IsProcessing = false;
        }
    }

    /// <summary>
    /// Verifies that an active article processing operation
    /// prevents update installation.
    /// </summary>
    [Test]
    public async Task InstallUpdate_ProcessingOperationActive_BlocksInstallation()
    {
        var service = new TestUpdateService
        {
            AvailableUpdate = new UpdateCheckResult(
                new Version(3, 0, 4),
                "Test release notes.")
        };

        var viewModel = new ShellViewModel(
            updateService: service);

        viewModel.ConfirmUpdateRestartRequested =
            () => Task.FromResult(true);

        await viewModel.CheckForUpdatesCommand.ExecuteAsync(null);

        viewModel.Workspace.Options.IsProcessingActive = true;

        try
        {
            await viewModel.InstallUpdateCommand.ExecuteAsync(null);

            Assert.Multiple(() =>
            {
                Assert.That(service.DownloadCallCount, Is.Zero);
                Assert.That(service.ApplyCallCount, Is.Zero);
                Assert.That(viewModel.IsUpdateAvailable, Is.True);
                Assert.That(viewModel.IsUpdateInProgress, Is.False);

                Assert.That(
                    viewModel.UpdateStatusMessage,
                    Does.Contain("Stop article processing"));
            });
        }
        finally
        {
            viewModel.Workspace.Options.IsProcessingActive = false;
        }
    }

    /// <summary>
    /// Verifies that installation is blocked if article processing
    /// becomes active during restart confirmation.
    /// </summary>
    [Test]
    public async Task InstallUpdate_BecomesBusyDuringConfirmation_BlocksDownload()
    {
        var service = new TestUpdateService
        {
            AvailableUpdate = new UpdateCheckResult(
                new Version(3, 0, 4),
                "Test release notes.")
        };

        var viewModel = new ShellViewModel(
            updateService: service);

        viewModel.ConfirmUpdateRestartRequested = () =>
        {
            viewModel.Workspace.Options.IsProcessing = true;

            return Task.FromResult(true);
        };

        await viewModel.CheckForUpdatesCommand.ExecuteAsync(null);

        try
        {
            await viewModel.InstallUpdateCommand.ExecuteAsync(null);

            Assert.Multiple(() =>
            {
                Assert.That(service.DownloadCallCount, Is.Zero);
                Assert.That(service.ApplyCallCount, Is.Zero);
                Assert.That(viewModel.IsUpdateAvailable, Is.True);
                Assert.That(viewModel.IsUpdateInProgress, Is.False);

                Assert.That(
                    viewModel.UpdateStatusMessage,
                    Does.Contain("currently busy"));
            });
        }
        finally
        {
            viewModel.Workspace.Options.IsProcessing = false;
        }
    }

    /// <summary>
    /// Verifies that an update cannot restart Twain if article
    /// processing becomes active during the download.
    /// </summary>
    [Test]
    public async Task InstallUpdate_BecomesBusyDuringDownload_BlocksRestart()
    {
        var service = new TestUpdateService
        {
            AvailableUpdate = new UpdateCheckResult(
                new Version(3, 0, 4),
                "Test release notes.")
        };

        var viewModel = new ShellViewModel(
            updateService: service);

        viewModel.ConfirmUpdateRestartRequested =
            () => Task.FromResult(true);

        service.DownloadHandler = () =>
        {
            viewModel.Workspace.Options.IsProcessing = true;

            return Task.CompletedTask;
        };

        await viewModel.CheckForUpdatesCommand.ExecuteAsync(null);

        try
        {
            await viewModel.InstallUpdateCommand.ExecuteAsync(null);

            Assert.Multiple(() =>
            {
                Assert.That(service.DownloadCallCount, Is.EqualTo(1));
                Assert.That(service.ApplyCallCount, Is.Zero);
                Assert.That(viewModel.IsUpdateAvailable, Is.True);
                Assert.That(viewModel.IsUpdateInProgress, Is.False);

                Assert.That(
                    viewModel.UpdateStatusMessage,
                    Does.Contain("has been downloaded"));

                Assert.That(
                    viewModel.InstallUpdateCommand.CanExecute(null),
                    Is.True);
            });
        }
        finally
        {
            viewModel.Workspace.Options.IsProcessing = false;
        }
    }

    /// <summary>
    /// Verifies that an update check cannot be started while
    /// another update check is already in progress.
    /// </summary>
    [Test]
    public async Task CheckForUpdates_AlreadyChecking_BlocksDuplicateRequest()
    {
        var completion =
            new TaskCompletionSource<UpdateCheckResult>(
                TaskCreationOptions.RunContinuationsAsynchronously);

        var service = new TestUpdateService
        {
            CheckHandler = () => completion.Task
        };

        var viewModel = new ShellViewModel(
            updateService: service);

        Task firstCheck =
            viewModel.CheckForUpdatesCommand.ExecuteAsync(null);

        try
        {
            Assert.Multiple(() =>
            {
                Assert.That(viewModel.IsUpdateInProgress, Is.True);

                Assert.That(
                    viewModel.CheckForUpdatesCommand.CanExecute(null),
                    Is.False);

                Assert.That(
                    viewModel.InstallUpdateCommand.CanExecute(null),
                    Is.False);
            });

            await viewModel.CheckForUpdatesCommand.ExecuteAsync(null);

            Assert.That(service.CheckCallCount, Is.EqualTo(1));
        }
        finally
        {
            completion.TrySetResult(null);

            await firstCheck;
        }

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.IsUpdateInProgress, Is.False);

            Assert.That(
                viewModel.CheckForUpdatesCommand.CanExecute(null),
                Is.True);
        });
    }

    /// <summary>
    /// Verifies that neither another update check nor another
    /// installation can begin while an update is downloading.
    /// </summary>
    [Test]
    public async Task InstallUpdate_DownloadInProgress_BlocksOtherUpdateOperations()
    {
        var completion =
            new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);

        var service = new TestUpdateService
        {
            AvailableUpdate = new UpdateCheckResult(
                new Version(3, 0, 4),
                "Test release notes."),

            DownloadHandler = () => completion.Task
        };

        var viewModel = new ShellViewModel(
            updateService: service);

        viewModel.ConfirmUpdateRestartRequested =
            () => Task.FromResult(true);

        await viewModel.CheckForUpdatesCommand.ExecuteAsync(null);

        Task installation =
            viewModel.InstallUpdateCommand.ExecuteAsync(null);

        try
        {
            Assert.Multiple(() =>
            {
                Assert.That(viewModel.IsUpdateInProgress, Is.True);
                Assert.That(service.DownloadCallCount, Is.EqualTo(1));
                Assert.That(service.ApplyCallCount, Is.Zero);

                Assert.That(
                    viewModel.CheckForUpdatesCommand.CanExecute(null),
                    Is.False);

                Assert.That(
                    viewModel.InstallUpdateCommand.CanExecute(null),
                    Is.False);
            });

            await viewModel.CheckForUpdatesCommand.ExecuteAsync(null);
            await viewModel.InstallUpdateCommand.ExecuteAsync(null);

            Assert.Multiple(() =>
            {
                Assert.That(service.CheckCallCount, Is.EqualTo(1));
                Assert.That(service.DownloadCallCount, Is.EqualTo(1));
                Assert.That(service.ApplyCallCount, Is.Zero);
            });
        }
        finally
        {
            completion.TrySetResult(true);

            await installation;
        }

        Assert.Multiple(() =>
        {
            Assert.That(service.ApplyCallCount, Is.EqualTo(1));
            Assert.That(viewModel.IsUpdateInProgress, Is.False);
            Assert.That(viewModel.IsUpdateAvailable, Is.False);
        });
    }

    /// <summary>
    /// Verifies that a failed update download prevents installation
    /// and restores the update command state.
    /// </summary>
    [Test]
    public async Task InstallUpdate_DownloadFails_AllowsRetry()
    {
        var service = new TestUpdateService
        {
            AvailableUpdate = new UpdateCheckResult(
                new Version(3, 0, 4),
                "Test release notes."),

            DownloadException = new InvalidOperationException(
                "Simulated download failure.")
        };

        var viewModel = new ShellViewModel(
            updateService: service);

        viewModel.ConfirmUpdateRestartRequested =
            () => Task.FromResult(true);

        await viewModel.CheckForUpdatesCommand.ExecuteAsync(null);
        await viewModel.InstallUpdateCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(service.DownloadCallCount, Is.EqualTo(1));
            Assert.That(service.ApplyCallCount, Is.Zero);
            Assert.That(viewModel.IsUpdateAvailable, Is.True);
            Assert.That(viewModel.IsUpdateInProgress, Is.False);

            Assert.That(
                viewModel.UpdateStatusMessage,
                Does.Contain("Simulated download failure."));

            Assert.That(
                viewModel.CheckForUpdatesCommand.CanExecute(null),
                Is.True);

            Assert.That(
                viewModel.InstallUpdateCommand.CanExecute(null),
                Is.True);
        });
    }

    /// <summary>
    /// Verifies that an update installation failure is reported
    /// and allows the user to retry installation.
    /// </summary>
    [Test]
    public async Task InstallUpdate_ApplyFails_AllowsRetry()
    {
        var service = new TestUpdateService
        {
            AvailableUpdate = new UpdateCheckResult(
                new Version(3, 0, 4),
                "Test release notes."),

            ApplyException = new InvalidOperationException(
                "Simulated installation failure.")
        };

        var viewModel = new ShellViewModel(
            updateService: service);

        viewModel.ConfirmUpdateRestartRequested =
            () => Task.FromResult(true);

        await viewModel.CheckForUpdatesCommand.ExecuteAsync(null);
        await viewModel.InstallUpdateCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(service.DownloadCallCount, Is.EqualTo(1));
            Assert.That(service.ApplyCallCount, Is.EqualTo(1));
            Assert.That(viewModel.IsUpdateAvailable, Is.True);
            Assert.That(viewModel.IsUpdateInProgress, Is.False);

            Assert.That(
                viewModel.UpdateStatusMessage,
                Does.Contain("Simulated installation failure."));

            Assert.That(
                viewModel.CheckForUpdatesCommand.CanExecute(null),
                Is.True);

            Assert.That(
                viewModel.InstallUpdateCommand.CanExecute(null),
                Is.True);
        });
    }

    /// <summary>
    /// Verifies that a failed update download can be retried
    /// successfully without requiring another update check.
    /// </summary>
    [Test]
    public async Task InstallUpdate_RetryAfterDownloadFailure_Succeeds()
    {
        var service = new TestUpdateService
        {
            AvailableUpdate = new UpdateCheckResult(
                new Version(3, 0, 4),
                "Test release notes."),

            DownloadException = new InvalidOperationException(
                "Simulated download failure.")
        };

        var viewModel = new ShellViewModel(
            updateService: service);

        int confirmationCallCount = 0;

        viewModel.ConfirmUpdateRestartRequested = () =>
        {
            confirmationCallCount++;

            return Task.FromResult(true);
        };

        await viewModel.CheckForUpdatesCommand.ExecuteAsync(null);
        await viewModel.InstallUpdateCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(service.DownloadCallCount, Is.EqualTo(1));
            Assert.That(service.ApplyCallCount, Is.Zero);
            Assert.That(viewModel.IsUpdateAvailable, Is.True);
            Assert.That(viewModel.IsUpdateInProgress, Is.False);

            Assert.That(
                viewModel.InstallUpdateCommand.CanExecute(null),
                Is.True);
        });

        // Simulate resolution of the download failure.
        service.DownloadException = null;

        await viewModel.InstallUpdateCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(confirmationCallCount, Is.EqualTo(2));
            Assert.That(service.CheckCallCount, Is.EqualTo(1));
            Assert.That(service.DownloadCallCount, Is.EqualTo(2));
            Assert.That(service.ApplyCallCount, Is.EqualTo(1));
            Assert.That(viewModel.IsUpdateAvailable, Is.False);
            Assert.That(viewModel.IsUpdateInProgress, Is.False);

            Assert.That(
                viewModel.UpdateStatusMessage,
                Is.EqualTo("Installing update..."));

            Assert.That(
                viewModel.InstallUpdateCommand.CanExecute(null),
                Is.False);
        });
    }

    /// <summary>
    /// Verifies that update discovery, user confirmation,
    /// downloading and installation occur in the correct order.
    /// </summary>
    [Test]
    public async Task InstallUpdate_SuccessfulWorkflow_UsesCorrectOperationOrder()
    {
        var service = new TestUpdateService
        {
            AvailableUpdate = new UpdateCheckResult(
                new Version(3, 0, 4),
                "Test release notes.")
        };

        var viewModel = new ShellViewModel(
            updateService: service);

        viewModel.ConfirmUpdateRestartRequested = () =>
        {
            service.OperationHistory.Add("Confirm");

            return Task.FromResult(true);
        };

        await viewModel.CheckForUpdatesCommand.ExecuteAsync(null);
        await viewModel.InstallUpdateCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(
                service.OperationHistory,
                Is.EqualTo(new[]
                {
                "Check",
                "Confirm",
                "Download",
                "Apply"
                }));

            Assert.That(service.CheckCallCount, Is.EqualTo(1));
            Assert.That(service.DownloadCallCount, Is.EqualTo(1));
            Assert.That(service.ApplyCallCount, Is.EqualTo(1));
            Assert.That(viewModel.IsUpdateAvailable, Is.False);
            Assert.That(viewModel.IsUpdateInProgress, Is.False);
        });
    }

    /// <summary>
    /// Provides simulated update operations for testing the
    /// application update workflow.
    /// </summary>
    private sealed class TestUpdateService : IUpdateService
    {
        public UpdateCheckResult AvailableUpdate { get; set; }

        public Exception CheckException { get; set; }

        public Exception DownloadException { get; set; }

        public Exception ApplyException { get; set; }

        public Func<Task<UpdateCheckResult>> CheckHandler { get; set; }

        public Func<Task> DownloadHandler { get; set; }

        public int CheckCallCount { get; private set; }

        public int DownloadCallCount { get; private set; }

        public int ApplyCallCount { get; private set; }

        public List<string> OperationHistory { get; } = new();

        public Task<UpdateCheckResult> CheckForUpdatesAsync(
            CancellationToken cancellationToken = default)
        {
            CheckCallCount++;

            OperationHistory.Add("Check");

            cancellationToken.ThrowIfCancellationRequested();

            if (CheckException != null)
            {
                return Task.FromException<UpdateCheckResult>(
                    CheckException);
            }

            if (CheckHandler != null)
            {
                return CheckHandler();
            }

            return Task.FromResult(AvailableUpdate);
        }

        public Task DownloadUpdateAsync(
            CancellationToken cancellationToken = default)
        {
            DownloadCallCount++;

            OperationHistory.Add("Download");

            cancellationToken.ThrowIfCancellationRequested();

            if (DownloadException != null)
            {
                return Task.FromException(DownloadException);
            }

            if (DownloadHandler != null)
            {
                return DownloadHandler();
            }

            return Task.CompletedTask;
        }

        public void ApplyUpdateAndRestart()
        {
            ApplyCallCount++;

            OperationHistory.Add("Apply");

            if (ApplyException != null)
            {
                throw ApplyException;
            }
        }
    }


}