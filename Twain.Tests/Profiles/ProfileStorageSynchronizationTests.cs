using NUnit.Framework;
using Twain.Core.Profiles;

namespace Twain.Tests.Profiles;

[TestFixture]
[NonParallelizable]
public sealed class ProfileStorageSynchronizationTests
{
    [Test]
    public void Acquire_ReturnsDisposableLease()
    {
        using IDisposable lease =
            ProfileStorageSynchronization.Acquire();

        Assert.That(lease, Is.Not.Null);
    }

    [Test]
    public void Acquire_SameThread_CanAcquireRecursively()
    {
        using IDisposable first =
            ProfileStorageSynchronization.Acquire();

        using IDisposable second =
            ProfileStorageSynchronization.Acquire();

        Assert.That(second, Is.Not.Null);
    }

    [Test]
    public void Acquire_DisposedLease_CanBeReacquired()
    {
        IDisposable first =
            ProfileStorageSynchronization.Acquire();

        first.Dispose();

        using IDisposable second =
            ProfileStorageSynchronization.Acquire();

        Assert.That(second, Is.Not.Null);
    }

    [Test]
    public void Acquire_LeaseCanBeDisposedRepeatedly()
    {
        IDisposable lease =
            ProfileStorageSynchronization.Acquire();

        lease.Dispose();

        Assert.DoesNotThrow(
            () => lease.Dispose());
    }

    [Test]
    public void Acquire_Exception_ReleasesMutex()
    {
        Assert.Throws<InvalidOperationException>(() =>
        {
            using IDisposable lease =
                ProfileStorageSynchronization.Acquire();

            throw new InvalidOperationException(
                "Simulated storage failure.");
        });

        Task<bool> verification = Task.Run(() =>
        {
            using IDisposable lease =
                ProfileStorageSynchronization.Acquire();

            return true;
        });

        Assert.That(
            verification.GetAwaiter().GetResult(),
            Is.True);
    }

    [Test]
    public void Acquire_ConcurrentThread_WaitsForRelease()
    {
        using ManualResetEventSlim started = new(false);

        using ManualResetEventSlim entered = new(false);

        Task worker;

        using (ProfileStorageSynchronization.Acquire())
        {
            worker = Task.Run(() =>
            {
                started.Set();

                using IDisposable lease =
                    ProfileStorageSynchronization.Acquire();

                entered.Set();
            });

            Assert.That(
                started.Wait(TimeSpan.FromSeconds(5)),
                Is.True);

            Assert.That(
                entered.Wait(TimeSpan.FromMilliseconds(250)),
                Is.False);
        }

        worker.GetAwaiter().GetResult();

        Assert.That(entered.IsSet, Is.True);
    }
}