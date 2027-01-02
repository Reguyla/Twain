using NUnit.Framework;
using Twain.UI.Captcha.BrowserVerification;

namespace Twain.Tests.UI.Captcha;

/// <summary>
/// Provides regression coverage for shared CAPTCHA
/// browser verification session state.
/// </summary>
[TestFixture]
[Category("Captcha")]
public class BrowserVerificationSessionTests
{
    [Test]
    public void Constructor_CreatesValidVerificationId()
    {
        BrowserVerificationSession session = new();

        Assert.That(
            Guid.TryParseExact(
                session.VerificationId,
                "N",
                out Guid verificationId),
            Is.True);

        Assert.That(
            verificationId,
            Is.Not.EqualTo(Guid.Empty));
    }

    [Test]
    public void Constructor_CreatesUniqueVerificationIds()
    {
        BrowserVerificationSession first = new();
        BrowserVerificationSession second = new();

        Assert.That(
            first.VerificationId,
            Is.Not.EqualTo(second.VerificationId));
    }

    [Test]
    public void Constructor_CreatesPendingSession()
    {
        BrowserVerificationSession session = new();

        Assert.That(session.IsInitialized, Is.False);
        Assert.That(session.IsCompleted, Is.False);

        Assert.That(
            session.InitializationCompletion.Task.IsCompleted,
            Is.False);

        Assert.That(
            session.Completion.Task.IsCompleted,
            Is.False);
    }

    [Test]
    public void InitializationCompletes_UpdatesSessionState()
    {
        BrowserVerificationSession session = new();

        session.InitializationCompletion.SetResult(true);

        Assert.That(session.IsInitialized, Is.True);
        Assert.That(session.IsCompleted, Is.False);
    }

    [Test]
    public async Task VerificationCompletes_PreservesResponse()
    {
        BrowserVerificationSession session = new();

        IReadOnlyDictionary<string, string> response =
            new Dictionary<string, string>
            {
                ["captchaid"] = "example-challenge",
                ["captchaword"] = "example-token"
            };

        session.Completion.SetResult(response);

        Assert.That(session.IsCompleted, Is.True);
        Assert.That(session.IsInitialized, Is.False);

        Assert.That(
            await session.Completion.Task,
            Is.SameAs(response));
    }

    [Test]
    public async Task VerificationFails_PreservesException()
    {
        BrowserVerificationSession session = new();

        InvalidOperationException expectedException =
            new("Example verification failure.");

        session.Completion.SetException(expectedException);

        Assert.That(session.IsCompleted, Is.True);
        Assert.That(session.IsInitialized, Is.False);

        InvalidOperationException? exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                async () =>
                {
                    await session.Completion.Task;
                });

        Assert.That(
            exception,
            Is.SameAs(expectedException));
    }

    [Test]
    public async Task VerificationCanceled_UpdatesSessionState()
    {
        BrowserVerificationSession session = new();

        using CancellationTokenSource cancellation = new();

        cancellation.Cancel();

        session.Completion.SetCanceled(cancellation.Token);

        Assert.That(session.IsCompleted, Is.True);
        Assert.That(session.IsInitialized, Is.False);
        Assert.That(session.Completion.Task.IsCanceled, Is.True);

        OperationCanceledException? exception =
            await Assert.CatchAsync<OperationCanceledException>(
                async () =>
                {
                    await session.Completion.Task;
                });

        Assert.That(
            exception?.CancellationToken,
            Is.EqualTo(cancellation.Token));
    }

    [Test]
    public void SeparateSessions_MaintainIndependentState()
    {
        BrowserVerificationSession first = new();
        BrowserVerificationSession second = new();

        first.InitializationCompletion.SetResult(true);

        first.Completion.SetResult(
            new Dictionary<string, string>());

        Assert.That(first.IsInitialized, Is.True);
        Assert.That(first.IsCompleted, Is.True);

        Assert.That(second.IsInitialized, Is.False);
        Assert.That(second.IsCompleted, Is.False);
    }

    [Test]
    public async Task VerificationCompletesTwice_PreservesFirstResponse()
    {
        BrowserVerificationSession session = new();

        IReadOnlyDictionary<string, string> firstResponse =
            new Dictionary<string, string>
            {
                ["captchaword"] = "first-token"
            };

        IReadOnlyDictionary<string, string> secondResponse =
            new Dictionary<string, string>
            {
                ["captchaword"] = "second-token"
            };

        Assert.That(
            session.Completion.TrySetResult(firstResponse),
            Is.True);

        Assert.That(
            session.Completion.TrySetResult(secondResponse),
            Is.False);

        Assert.That(
            await session.Completion.Task,
            Is.SameAs(firstResponse));
    }
}