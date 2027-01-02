using Microsoft.Extensions.Time.Testing;
using NUnit.Framework;
using Twain.UI.Captcha.BrowserVerification;

namespace Twain.Tests.UI.Captcha.BrowserVerification;

/// <summary>
/// Provides regression coverage for shared CAPTCHA browser
/// initialization, timeout and cancellation behavior.
/// </summary>
[TestFixture]
[Category("Captcha")]
public class BrowserVerificationInitializationTests
{
    private static readonly TimeSpan InitializationTimeout =
        TimeSpan.FromSeconds(30);

    /// <summary>
    /// Verifies that successful browser initialization
    /// completes the initialization wait.
    /// </summary>
    [Test]
    public async Task WaitForInitializationAsync_InitializationCompletes_Returns()
    {
        FakeTimeProvider timeProvider = new();

        var (initialization, completion) =
            CreateCompletionSources();

        Task waitTask = BrowserVerificationInitialization
            .WaitForInitializationAsync(
                initialization.Task,
                completion.Task,
                InitializationTimeout,
                timeProvider,
                CancellationToken.None);

        Assert.That(waitTask.IsCompleted, Is.False);

        initialization.SetResult(true);

        await waitTask;

        Assert.That(waitTask.IsCompletedSuccessfully, Is.True);
        Assert.That(completion.Task.IsCompleted, Is.False);
    }

    /// <summary>
    /// Verifies that verification may complete before
    /// an initialization notification is received.
    /// </summary>
    [Test]
    public async Task WaitForInitializationAsync_VerificationCompletesFirst_Returns()
    {
        FakeTimeProvider timeProvider = new();

        var (initialization, completion) =
            CreateCompletionSources();

        Task waitTask = BrowserVerificationInitialization
            .WaitForInitializationAsync(
                initialization.Task,
                completion.Task,
                InitializationTimeout,
                timeProvider,
                CancellationToken.None);

        completion.SetResult(true);

        await waitTask;

        Assert.That(waitTask.IsCompletedSuccessfully, Is.True);
        Assert.That(initialization.Task.IsCompleted, Is.False);
    }

    /// <summary>
    /// Verifies that verification failures terminate
    /// the initialization wait and preserve the failure.
    /// </summary>
    [Test]
    public async Task WaitForInitializationAsync_VerificationFailsFirst_PreservesFailure()
    {
        FakeTimeProvider timeProvider = new();

        var (initialization, completion) =
            CreateCompletionSources();

        Task waitTask = BrowserVerificationInitialization
            .WaitForInitializationAsync(
                initialization.Task,
                completion.Task,
                InitializationTimeout,
                timeProvider,
                CancellationToken.None);

        InvalidOperationException expectedException =
            new("Example verification failure.");

        completion.SetException(expectedException);

        await waitTask;

        Assert.That(waitTask.IsCompletedSuccessfully, Is.True);
        Assert.That(initialization.Task.IsCompleted, Is.False);

        InvalidOperationException? exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                async () =>
                {
                    await completion.Task;
                });

        Assert.That(exception, Is.SameAs(expectedException));
    }

    /// <summary>
    /// Verifies that browser initialization does not
    /// time out before the configured timeout.
    /// </summary>
    [Test]
    public async Task WaitForInitializationAsync_BeforeTimeout_RemainsPending()
    {
        FakeTimeProvider timeProvider = new();

        var (initialization, completion) =
            CreateCompletionSources();

        Task waitTask = BrowserVerificationInitialization
            .WaitForInitializationAsync(
                initialization.Task,
                completion.Task,
                InitializationTimeout,
                timeProvider,
                CancellationToken.None);

        timeProvider.Advance(
            InitializationTimeout -
            TimeSpan.FromMilliseconds(1));

        Assert.That(waitTask.IsCompleted, Is.False);

        initialization.SetResult(true);

        await waitTask;

        Assert.That(waitTask.IsCompletedSuccessfully, Is.True);
    }

    /// <summary>
    /// Verifies that browser initialization times out
    /// when neither initialization nor verification completes.
    /// </summary>
    [Test]
    public async Task WaitForInitializationAsync_TimeoutReached_ThrowsTimeoutException()
    {
        FakeTimeProvider timeProvider = new();

        var (initialization, completion) =
            CreateCompletionSources();

        Task waitTask = BrowserVerificationInitialization
            .WaitForInitializationAsync(
                initialization.Task,
                completion.Task,
                InitializationTimeout,
                timeProvider,
                CancellationToken.None);

        timeProvider.Advance(InitializationTimeout);

        TimeoutException? exception =
            await Assert.ThrowsAsync<TimeoutException>(
                async () =>
                {
                    await waitTask;
                });

        Assert.That(
            exception?.Message,
            Is.EqualTo(
                "The CAPTCHA browser initialization timed out."));

        Assert.That(initialization.Task.IsCompleted, Is.False);
        Assert.That(completion.Task.IsCompleted, Is.False);
    }

    /// <summary>
    /// Verifies that an already canceled operation
    /// does not begin waiting for initialization.
    /// </summary>
    [Test]
    public async Task WaitForInitializationAsync_AlreadyCanceled_ThrowsCancellation()
    {
        FakeTimeProvider timeProvider = new();

        var (initialization, completion) =
            CreateCompletionSources();

        using CancellationTokenSource cancellation = new();

        cancellation.Cancel();

        Task waitTask = BrowserVerificationInitialization
            .WaitForInitializationAsync(
                initialization.Task,
                completion.Task,
                InitializationTimeout,
                timeProvider,
                cancellation.Token);

        OperationCanceledException? exception =
            await Assert.ThrowsAsync<OperationCanceledException>(
                async () =>
                {
                    await waitTask;
                });

        Assert.That(
            exception?.CancellationToken,
            Is.EqualTo(cancellation.Token));
    }

    /// <summary>
    /// Verifies that cancellation interrupts an active
    /// browser initialization wait.
    /// </summary>
    [Test]
    public async Task WaitForInitializationAsync_CanceledDuringWait_ThrowsCancellation()
    {
        FakeTimeProvider timeProvider = new();

        var (initialization, completion) =
            CreateCompletionSources();

        using CancellationTokenSource cancellation = new();

        Task waitTask = BrowserVerificationInitialization
            .WaitForInitializationAsync(
                initialization.Task,
                completion.Task,
                InitializationTimeout,
                timeProvider,
                cancellation.Token);

        Assert.That(waitTask.IsCompleted, Is.False);

        cancellation.Cancel();

        OperationCanceledException? exception =
            await Assert.ThrowsAsync<OperationCanceledException>(
                async () =>
                {
                    await waitTask;
                });

        Assert.That(
            exception?.CancellationToken,
            Is.EqualTo(cancellation.Token));

        Assert.That(initialization.Task.IsCompleted, Is.False);
        Assert.That(completion.Task.IsCompleted, Is.False);
    }

    /// <summary>
    /// Verifies that the initialization timeout does not
    /// impose a time limit on subsequent verification.
    /// </summary>
    [Test]
    public async Task WaitForInitializationAsync_AfterInitialization_VerificationRemainsPending()
    {
        FakeTimeProvider timeProvider = new();

        var (initialization, completion) =
            CreateCompletionSources();

        Task waitTask = BrowserVerificationInitialization
            .WaitForInitializationAsync(
                initialization.Task,
                completion.Task,
                InitializationTimeout,
                timeProvider,
                CancellationToken.None);

        initialization.SetResult(true);

        await waitTask;

        timeProvider.Advance(TimeSpan.FromMinutes(10));

        Assert.That(waitTask.IsCompletedSuccessfully, Is.True);
        Assert.That(completion.Task.IsCompleted, Is.False);

        completion.SetResult(true);

        Assert.That(await completion.Task, Is.True);
    }

    /// <summary>
    /// Creates independent completion sources for browser
    /// initialization and verification.
    /// </summary>
    private static (
        TaskCompletionSource<bool> Initialization,
        TaskCompletionSource<bool> Completion)
        CreateCompletionSources()
    {
        return (
            new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously),
            new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously));
    }
}