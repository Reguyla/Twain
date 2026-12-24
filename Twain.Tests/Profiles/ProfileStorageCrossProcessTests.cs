using System.Diagnostics;
using NUnit.Framework;
using Twain.Core.Profiles;

namespace Twain.Tests.Profiles;

[TestFixture]
[NonParallelizable]
[Category("Integration")]
public sealed class ProfileStorageCrossProcessTests
{
    private const string WorkerEnvironmentVariable =
        "TWAIN_PROFILE_STORAGE_TEST_DIRECTORY";

    private const string WorkerTestName =
        "Twain.Tests.Profiles." +
        "ProfileStorageCrossProcessTests." +
        "MutexWorker";

    private const string ProfileWorkerTestName =
    "Twain.Tests.Profiles." +
    "ProfileStorageCrossProcessTests." +
    "ProfileCreationWorker";

    private const string RevisionWorkerTestName =
    "Twain.Tests.Profiles." +
    "ProfileStorageCrossProcessTests." +
    "ProfileRevisionWorker";

    private const string InterruptedWorkerTestName =
    "Twain.Tests.Profiles." +
    "ProfileStorageCrossProcessTests." +
    "InterruptedStorageWorker";

    [Test]
    public void Acquire_SeparateProcess_WaitsForRelease()
    {
        // Prevent recursive execution in a worker process.
        if (!string.IsNullOrEmpty(
                Environment.GetEnvironmentVariable(
                    WorkerEnvironmentVariable)))
        {
            Assert.Ignore(
                "Not executed inside a worker process.");
        }

        string directory = Path.Combine(
            Path.GetTempPath(),
            "TwainProfileStorageCrossProcessTests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(directory);

        string readyFile = Path.Combine(
            directory,
            "worker-ready");

        string acquiredFile = Path.Combine(
            directory,
            "worker-acquired");

        Process? worker = null;

        try
        {
            using (ProfileStorageSynchronization.Acquire())
            {
                worker = StartWorker(directory);

                Assert.That(
                    WaitForFile(
                        readyFile,
                        worker,
                        TimeSpan.FromSeconds(30)),
                    Is.True,
                    "The worker process did not start.");

                Assert.That(
                    WaitForFile(
                        acquiredFile,
                        worker,
                        TimeSpan.FromMilliseconds(500)),
                    Is.False,
                    "The worker acquired an already-owned mutex.");
            }

            // The parent has now released the mutex.
            Assert.That(
                WaitForFile(
                    acquiredFile,
                    worker,
                    TimeSpan.FromSeconds(10)),
                Is.True,
                "The worker did not acquire the released mutex.");

            Assert.That(
                worker.WaitForExit(30000),
                Is.True,
                "The worker process did not exit.");

            Assert.That(
                worker.ExitCode,
                Is.Zero,
                "The worker test failed.");
        }
        finally
        {
            if (worker is not null)
            {
                try
                {
                    if (!worker.HasExited)
                    {
                        worker.Kill(entireProcessTree: true);

                        worker.WaitForExit(5000);
                    }
                }
                finally
                {
                    worker.Dispose();
                }
            }

            if (Directory.Exists(directory))
            {
                Directory.Delete(
                    directory,
                    recursive: true);
            }
        }
    }

    [Test]
    public void MutexWorker()
    {
        string? directory =
            Environment.GetEnvironmentVariable(
                WorkerEnvironmentVariable);

        if (string.IsNullOrWhiteSpace(directory))
        {
            Assert.Ignore(
                "This test is executed by a separate " +
                "profile storage integration test process.");

            return;
        }

        string readyFile = Path.Combine(
            directory,
            "worker-ready");

        string acquiredFile = Path.Combine(
            directory,
            "worker-acquired");

        File.WriteAllText(
            readyFile,
            string.Empty);

        using IDisposable storageLock =
            ProfileStorageSynchronization.Acquire();

        File.WriteAllText(
            acquiredFile,
            string.Empty);
    }

    private static Process StartWorker(
        string directory,
        string testName = WorkerTestName)
    {
        string assemblyPath =
            typeof(ProfileStorageCrossProcessTests)
                .Assembly.Location;

        ProcessStartInfo startInfo = new()
        {
            FileName = "dotnet",

            UseShellExecute = false,

            CreateNoWindow = true,

            WorkingDirectory =
                Path.GetDirectoryName(assemblyPath)!
        };

        startInfo.ArgumentList.Add("vstest");

        startInfo.ArgumentList.Add(assemblyPath);

        startInfo.ArgumentList.Add(
            $"/TestCaseFilter:FullyQualifiedName={testName}");

        startInfo.Environment[WorkerEnvironmentVariable] =
            directory;

        return Process.Start(startInfo)
            ?? throw new InvalidOperationException(
                "Unable to start the profile storage " +
                "integration test worker.");
    }

    [Test]
    public void SaveProfile_SeparateProcesses_PreservesAllProfiles()
    {
        if (!string.IsNullOrEmpty(
                Environment.GetEnvironmentVariable(
                    WorkerEnvironmentVariable)))
        {
            Assert.Ignore(
                "Not executed inside a worker process.");
        }

        const int profilesPerProcess = 20;

        string directory = Path.Combine(
            Path.GetTempPath(),
            "TwainProfileStorageCrossProcessTests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(directory);

        string filePath = Path.Combine(
            directory,
            "profiles.json");

        string readyFile = Path.Combine(
            directory,
            "worker-ready");

        string startFile = Path.Combine(
            directory,
            "start-creation");

        Process? worker = null;

        try
        {
            JsonProfileMetadataStore metadataStore = new(
                filePath,
                filePath + ".bak");

            JsonProfileStore store = new(
                metadataStore,
                new UnavailableCredentialStore());

            worker = StartWorker(
                directory,
                ProfileWorkerTestName);

            Assert.That(
                WaitForFile(
                    readyFile,
                    worker,
                    TimeSpan.FromSeconds(30)),
                Is.True,
                "The profile creation worker did not start.");

            File.WriteAllText(
                startFile,
                string.Empty);

            for (int index = 1;
                 index <= profilesPerProcess;
                 index++)
            {
                Profile profile = new()
                {
                    Username = $"ParentUser{index}",

                    Notes = $"Parent profile {index}"
                };

                store.SaveProfile(profile);
            }

            Assert.That(
                worker.WaitForExit(30000),
                Is.True,
                "The profile creation worker did not exit.");

            Assert.That(
                worker.ExitCode,
                Is.Zero,
                "The profile creation worker failed.");

            ProfileStorageDocument document =
                metadataStore.Load();

            int expectedCount =
                profilesPerProcess * 2;

            Assert.Multiple(() =>
            {
                Assert.That(
                    document.Profiles,
                    Has.Count.EqualTo(expectedCount));

                Assert.That(
                    document.Profiles
                        .Select(profile => profile.ID)
                        .Distinct()
                        .Count(),
                    Is.EqualTo(expectedCount));

                Assert.That(
                    document.Profiles
                        .Select(profile => profile.CredentialID)
                        .Distinct()
                        .Count(),
                    Is.EqualTo(expectedCount));

                Assert.That(
                    document.Profiles
                        .Select(profile => profile.RevisionID)
                        .Distinct()
                        .Count(),
                    Is.EqualTo(expectedCount));

                Assert.That(
                    document.HighestAllocatedProfileID,
                    Is.EqualTo(expectedCount));

                for (int index = 1;
                     index <= profilesPerProcess;
                     index++)
                {
                    Assert.That(
                        store.GetProfile(
                            $"ParentUser{index}")?.Notes,
                        Is.EqualTo(
                            $"Parent profile {index}"));

                    Assert.That(
                        store.GetProfile(
                            $"WorkerUser{index}")?.Notes,
                        Is.EqualTo(
                            $"Worker profile {index}"));
                }
            });
        }
        finally
        {
            try
            {
                if (worker is not null)
                {
                    try
                    {
                        if (!worker.HasExited)
                        {
                            worker.Kill(
                                entireProcessTree: true);

                            worker.WaitForExit(5000);
                        }
                    }
                    finally
                    {
                        worker.Dispose();
                    }
                }
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(
                        directory,
                        recursive: true);
                }
            }
        }
    }

    [Test]
    public void ProfileCreationWorker()
    {
        string? directory =
            Environment.GetEnvironmentVariable(
                WorkerEnvironmentVariable);

        if (string.IsNullOrWhiteSpace(directory))
        {
            Assert.Ignore(
                "This test is executed by a separate " +
                "profile storage integration test process.");

            return;
        }

        const int profilesPerProcess = 20;

        string filePath = Path.Combine(
            directory,
            "profiles.json");

        string readyFile = Path.Combine(
            directory,
            "worker-ready");

        string startFile = Path.Combine(
            directory,
            "start-creation");

        JsonProfileMetadataStore metadataStore = new(
            filePath,
            filePath + ".bak");

        JsonProfileStore store = new(
            metadataStore,
            new UnavailableCredentialStore());

        File.WriteAllText(
            readyFile,
            string.Empty);

        Stopwatch stopwatch =
            Stopwatch.StartNew();

        while (!File.Exists(startFile))
        {
            if (stopwatch.Elapsed >=
                TimeSpan.FromSeconds(30))
            {
                Assert.Fail(
                    "Timed out waiting for the parent " +
                    "process to begin profile creation.");
            }

            Thread.Sleep(25);
        }

        for (int index = 1;
             index <= profilesPerProcess;
             index++)
        {
            Profile profile = new()
            {
                Username = $"WorkerUser{index}",

                Notes = $"Worker profile {index}"
            };

            store.SaveProfile(profile);
        }
    }

    private static bool WaitForFile(
        string filePath,
        Process process,
        TimeSpan timeout)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();

        while (stopwatch.Elapsed < timeout)
        {
            if (File.Exists(filePath))
                return true;

            if (process.HasExited)
                return File.Exists(filePath);

            Thread.Sleep(25);
        }

        return File.Exists(filePath);
    }

    [Test]
    public void SaveProfile_SeparateProcesses_RejectsStaleRevision()
    {
        if (!string.IsNullOrEmpty(
                Environment.GetEnvironmentVariable(
                    WorkerEnvironmentVariable)))
        {
            Assert.Ignore(
                "Not executed inside a worker process.");
        }

        string directory = Path.Combine(
            Path.GetTempPath(),
            "TwainProfileStorageCrossProcessTests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(directory);

        string filePath = Path.Combine(
            directory,
            "profiles.json");

        string readyFile = Path.Combine(
            directory,
            "worker-ready");

        string continueFile = Path.Combine(
            directory,
            "continue-update");

        string rejectedFile = Path.Combine(
            directory,
            "stale-update-rejected");

        Process? worker = null;

        try
        {
            JsonProfileMetadataStore metadataStore = new(
                filePath,
                filePath + ".bak");

            JsonProfileStore store = new(
                metadataStore,
                new UnavailableCredentialStore());

            Profile profile = new()
            {
                Username = "ExampleUser",
                Notes = "Original notes"
            };

            store.SaveProfile(profile);

            Guid originalRevision =
                metadataStore.Load()
                    .Profiles.Single().RevisionID;

            worker = StartWorker(
                directory,
                RevisionWorkerTestName);

            // The worker loads the original profile before
            // signalling that it is ready.
            Assert.That(
                WaitForFile(
                    readyFile,
                    worker,
                    TimeSpan.FromSeconds(30)),
                Is.True,
                "The profile revision worker did not start.");

            // Update the profile after the worker has loaded
            // its original revision.
            profile.Notes = "Parent updated notes";

            store.SaveProfile(profile);

            Guid updatedRevision =
                metadataStore.Load()
                    .Profiles.Single().RevisionID;

            Assert.That(
                updatedRevision,
                Is.Not.EqualTo(originalRevision));

            string expectedJson =
                File.ReadAllText(filePath);

            // Allow the worker to attempt its stale update.
            File.WriteAllText(
                continueFile,
                string.Empty);

            Assert.That(
                WaitForFile(
                    rejectedFile,
                    worker,
                    TimeSpan.FromSeconds(30)),
                Is.True,
                "The stale profile update was not rejected.");

            Assert.That(
                worker.WaitForExit(30000),
                Is.True,
                "The profile revision worker did not exit.");

            Assert.That(
                worker.ExitCode,
                Is.Zero,
                "The profile revision worker failed.");

            Profile? storedProfile =
                store.GetProfile(profile.ID);

            ProfileStorageDocument document =
                metadataStore.Load();

            Assert.Multiple(() =>
            {
                Assert.That(
                    storedProfile?.Notes,
                    Is.EqualTo("Parent updated notes"));

                Assert.That(
                    document.Profiles,
                    Has.Count.EqualTo(1));

                Assert.That(
                    document.Profiles.Single().RevisionID,
                    Is.EqualTo(updatedRevision));

                Assert.That(
                    File.ReadAllText(filePath),
                    Is.EqualTo(expectedJson));
            });
        }
        finally
        {
            try
            {
                if (worker is not null)
                {
                    try
                    {
                        if (!worker.HasExited)
                        {
                            worker.Kill(
                                entireProcessTree: true);

                            worker.WaitForExit(5000);
                        }
                    }
                    finally
                    {
                        worker.Dispose();
                    }
                }
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(
                        directory,
                        recursive: true);
                }
            }
        }
    }

    [Test]
    public void ProfileRevisionWorker()
    {
        string? directory =
            Environment.GetEnvironmentVariable(
                WorkerEnvironmentVariable);

        if (string.IsNullOrWhiteSpace(directory))
        {
            Assert.Ignore(
                "This test is executed by a separate " +
                "profile storage integration test process.");

            return;
        }

        string filePath = Path.Combine(
            directory,
            "profiles.json");

        string readyFile = Path.Combine(
            directory,
            "worker-ready");

        string continueFile = Path.Combine(
            directory,
            "continue-update");

        string rejectedFile = Path.Combine(
            directory,
            "stale-update-rejected");

        JsonProfileMetadataStore metadataStore = new(
            filePath,
            filePath + ".bak");

        JsonProfileStore store = new(
            metadataStore,
            new UnavailableCredentialStore());

        Profile? profile =
            store.GetProfile("ExampleUser");

        Assert.That(
            profile,
            Is.Not.Null,
            "The original profile could not be loaded.");

        Assert.That(
            profile!.Notes,
            Is.EqualTo("Original notes"));

        // Signal that the original revision has been loaded.
        File.WriteAllText(
            readyFile,
            string.Empty);

        Stopwatch stopwatch =
            Stopwatch.StartNew();

        while (!File.Exists(continueFile))
        {
            if (stopwatch.Elapsed >=
                TimeSpan.FromSeconds(30))
            {
                Assert.Fail(
                    "Timed out waiting for the parent " +
                    "process to update the profile.");
            }

            Thread.Sleep(25);
        }

        profile.Notes = "Worker outdated notes";

        InvalidOperationException? exception =
            Assert.Throws<InvalidOperationException>(
                () => store.SaveProfile(profile));

        Assert.That(
            exception!.Message,
            Does.Contain(
                "modified since it was loaded"));

        // Signal that the expected revision validation
        // exception was encountered.
        File.WriteAllText(
            rejectedFile,
            string.Empty);
    }

    [Test]
    public void Acquire_InterruptedProcess_DetectsAbandonedMutex()
    {
        if (!string.IsNullOrEmpty(
                Environment.GetEnvironmentVariable(
                    WorkerEnvironmentVariable)))
        {
            Assert.Ignore(
                "Not executed inside a worker process.");
        }

        string directory = Path.Combine(
            Path.GetTempPath(),
            "TwainProfileStorageCrossProcessTests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(directory);

        string acquiredFile = Path.Combine(
            directory,
            "worker-acquired");

        Process? worker = null;

        try
        {
            // Initialize the parent's mutex handle before
            // starting the worker. This keeps the named
            // mutex alive after the worker terminates.
            using (ProfileStorageSynchronization.Acquire())
            {
            }

            worker = StartWorker(
                directory,
                InterruptedWorkerTestName);

            Assert.That(
                WaitForFile(
                    acquiredFile,
                    worker,
                    TimeSpan.FromSeconds(30)),
                Is.True,
                "The worker did not acquire the storage mutex.");

            // Terminate the worker without allowing it
            // to release the mutex normally.
            worker.Kill(entireProcessTree: true);

            Assert.That(
                worker.WaitForExit(30000),
                Is.True,
                "The interrupted worker did not exit.");

            InvalidOperationException? exception =
                Assert.Throws<InvalidOperationException>(
                    () =>
                    {
                        using IDisposable storageLock =
                            ProfileStorageSynchronization.Acquire();
                    });

            Assert.Multiple(() =>
            {
                Assert.That(
                    exception!.InnerException,
                    Is.TypeOf<AbandonedMutexException>());

                Assert.That(
                    exception.Message,
                    Does.Contain(
                        "profile storage operation was interrupted"));
            });

            // Confirm that detecting the abandoned mutex
            // does not leave the synchronization mechanism
            // permanently locked.
            Assert.DoesNotThrow(() =>
            {
                using IDisposable storageLock =
                    ProfileStorageSynchronization.Acquire();
            });
        }
        finally
        {
            try
            {
                if (worker is not null)
                {
                    try
                    {
                        if (!worker.HasExited)
                        {
                            worker.Kill(
                                entireProcessTree: true);

                            worker.WaitForExit(5000);
                        }
                    }
                    finally
                    {
                        worker.Dispose();
                    }
                }
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(
                        directory,
                        recursive: true);
                }
            }
        }
    }

    [Test]
    public void InterruptedStorageWorker()
    {
        string? directory =
            Environment.GetEnvironmentVariable(
                WorkerEnvironmentVariable);

        if (string.IsNullOrWhiteSpace(directory))
        {
            Assert.Ignore(
                "This test is executed by a separate " +
                "profile storage integration test process.");

            return;
        }

        string acquiredFile = Path.Combine(
            directory,
            "worker-acquired");

        using IDisposable storageLock =
            ProfileStorageSynchronization.Acquire();

        File.WriteAllText(
            acquiredFile,
            string.Empty);

        // Keep ownership of the mutex until the parent
        // process forcibly terminates this worker.
        Thread.Sleep(TimeSpan.FromSeconds(60));

        Assert.Fail(
            "The parent process did not terminate " +
            "the interrupted storage worker.");
    }
}