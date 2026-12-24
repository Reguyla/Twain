using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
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

    private static Process StartWorker(string directory)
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
            $"/TestCaseFilter:FullyQualifiedName={WorkerTestName}");

        startInfo.Environment[WorkerEnvironmentVariable] =
            directory;

        return Process.Start(startInfo)
            ?? throw new InvalidOperationException(
                "Unable to start the profile storage " +
                "integration test worker.");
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
}