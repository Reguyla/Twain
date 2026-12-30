using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Twain.UI.Captcha.BrowserVerification;

namespace Twain.Tests.UI.Captcha;

[TestFixture]
[Category("Captcha")]
public sealed class HCaptchaBrowserMessageTests
{
    private const string VerificationId =
        "verification-123";

    private const string ChallengeId =
        "challenge-456";

    private const string VerificationToken =
        "example-verification-token";

    #region Helpers

    private static (
        TaskCompletionSource<bool> Initialization,
        TaskCompletionSource<IReadOnlyDictionary<string, string>>
            Completion)
        CreateCompletionSources()
    {
        return (
            new(TaskCreationOptions.RunContinuationsAsynchronously),
            new(TaskCreationOptions.RunContinuationsAsynchronously));
    }

    private static void ProcessMessage(
        string message,
        TaskCompletionSource<bool> initialization,
        TaskCompletionSource<IReadOnlyDictionary<string, string>>
            completion)
    {
        HCaptchaBrowserProvider.ProcessBrowserMessage(
            message,
            VerificationId,
            ChallengeId,
            initialization,
            completion);
    }

    #endregion

    #region JSON validation

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("invalid-json")]
    [TestCase("{")]
    [TestCase("{\"type\":")]
    [TestCase("null")]
    [TestCase("true")]
    [TestCase("123")]
    [TestCase("\"message\"")]
    [TestCase("[]")]
    public void ProcessBrowserMessage_InvalidJsonOrRoot_IsIgnored(
        string message)
    {
        var (initialization, completion) =
            CreateCompletionSources();

        Assert.DoesNotThrow(() =>
            ProcessMessage(
                message,
                initialization,
                completion));

        Assert.Multiple(() =>
        {
            Assert.That(
                initialization.Task.IsCompleted,
                Is.False);

            Assert.That(
                completion.Task.IsCompleted,
                Is.False);
        });
    }

    #endregion

    #region Verification identity

    [TestCase("""{"type":"initialized"}""")]
    [TestCase("""{"verificationId":null,"type":"initialized"}""")]
    [TestCase("""{"verificationId":123,"type":"initialized"}""")]
    [TestCase("""{"verificationId":true,"type":"initialized"}""")]
    [TestCase("""{"verificationId":{},"type":"initialized"}""")]
    [TestCase("""{"verificationId":[],"type":"initialized"}""")]
    [TestCase("""{"verificationId":"","type":"initialized"}""")]
    [TestCase("""{"verificationId":"different-id","type":"initialized"}""")]
    [TestCase("""{"verificationId":"VERIFICATION-123","type":"initialized"}""")]
    public void ProcessBrowserMessage_InvalidVerificationId_IsIgnored(
        string message)
    {
        var (initialization, completion) =
            CreateCompletionSources();

        ProcessMessage(
            message,
            initialization,
            completion);

        Assert.Multiple(() =>
        {
            Assert.That(
                initialization.Task.IsCompleted,
                Is.False);

            Assert.That(
                completion.Task.IsCompleted,
                Is.False);
        });
    }

    #endregion

    #region Message type validation

    [TestCase("""{"verificationId":"verification-123"}""")]
    [TestCase("""{"verificationId":"verification-123","type":null}""")]
    [TestCase("""{"verificationId":"verification-123","type":123}""")]
    [TestCase("""{"verificationId":"verification-123","type":true}""")]
    [TestCase("""{"verificationId":"verification-123","type":{}}""")]
    [TestCase("""{"verificationId":"verification-123","type":[]}""")]
    [TestCase("""{"verificationId":"verification-123","type":""}""")]
    [TestCase("""{"verificationId":"verification-123","type":"unknown"}""")]
    [TestCase("""{"verificationId":"verification-123","type":"INITIALIZED"}""")]
    public void ProcessBrowserMessage_InvalidMessageType_IsIgnored(
        string message)
    {
        var (initialization, completion) =
            CreateCompletionSources();

        ProcessMessage(
            message,
            initialization,
            completion);

        Assert.Multiple(() =>
        {
            Assert.That(
                initialization.Task.IsCompleted,
                Is.False);

            Assert.That(
                completion.Task.IsCompleted,
                Is.False);
        });
    }

    #endregion

    #region Initialization

    [Test]
    public async Task ProcessBrowserMessage_Initialized_CompletesInitialization()
    {
        var (initialization, completion) =
            CreateCompletionSources();

        ProcessMessage(
            """
            {
                "verificationId": "verification-123",
                "type": "initialized"
            }
            """,
            initialization,
            completion);

        Assert.Multiple(() =>
        {
            Assert.That(
                initialization.Task.IsCompletedSuccessfully,
                Is.True);

            Assert.That(
                completion.Task.IsCompleted,
                Is.False);
        });

        Assert.That(
            await initialization.Task,
            Is.True);
    }

    #endregion

    #region Token validation

    [TestCase("""{"verificationId":"verification-123","type":"success"}""")]
    [TestCase("""{"verificationId":"verification-123","type":"success","token":null}""")]
    [TestCase("""{"verificationId":"verification-123","type":"success","token":123}""")]
    [TestCase("""{"verificationId":"verification-123","type":"success","token":true}""")]
    [TestCase("""{"verificationId":"verification-123","type":"success","token":{}}""")]
    [TestCase("""{"verificationId":"verification-123","type":"success","token":[]}""")]
    public void ProcessBrowserMessage_MissingOrNonStringToken_IsIgnored(
        string message)
    {
        var (initialization, completion) =
            CreateCompletionSources();

        ProcessMessage(
            message,
            initialization,
            completion);

        Assert.Multiple(() =>
        {
            Assert.That(
                initialization.Task.IsCompleted,
                Is.False);

            Assert.That(
                completion.Task.IsCompleted,
                Is.False);
        });
    }

    [TestCase("""{"verificationId":"verification-123","type":"success","token":""}""")]
    [TestCase("""{"verificationId":"verification-123","type":"success","token":" "}""")]
    [TestCase("""{"verificationId":"verification-123","type":"success","token":"   "}""")]
    [TestCase("""{"verificationId":"verification-123","type":"success","token":"\t"}""")]
    public async Task ProcessBrowserMessage_EmptyToken_ReportsFailure(
        string message)
    {
        var (initialization, completion) =
            CreateCompletionSources();

        ProcessMessage(
            message,
            initialization,
            completion);

        Assert.That(
            completion.Task.IsFaulted,
            Is.True);

        InvalidOperationException? exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                async () =>
                {
                    await completion.Task;
                });

        Assert.That(
            exception!.Message,
            Is.EqualTo(
                "hCaptcha returned an empty verification token."));
    }

    #endregion

    #region Successful verification

    [Test]
    public async Task ProcessBrowserMessage_ValidToken_ReturnsResponseParameters()
    {
        var (initialization, completion) =
            CreateCompletionSources();

        ProcessMessage(
            """
            {
                "verificationId": "verification-123",
                "type": "success",
                "token": "example-verification-token"
            }
            """,
            initialization,
            completion);

        Assert.That(
            completion.Task.IsCompletedSuccessfully,
            Is.True);

        IReadOnlyDictionary<string, string> response =
            await completion.Task;

        Assert.Multiple(() =>
        {
            Assert.That(
                response.Count,
                Is.EqualTo(2));

            Assert.That(
                response["captchaid"],
                Is.EqualTo(ChallengeId));

            Assert.That(
                response["captchaword"],
                Is.EqualTo(VerificationToken));
        });
    }

    [Test]
    public async Task ProcessBrowserMessage_InitializedThenSuccess_CompletesBothTasks()
    {
        var (initialization, completion) =
            CreateCompletionSources();

        ProcessMessage(
            """
            {
                "verificationId": "verification-123",
                "type": "initialized"
            }
            """,
            initialization,
            completion);

        ProcessMessage(
            """
            {
                "verificationId": "verification-123",
                "type": "success",
                "token": "example-verification-token"
            }
            """,
            initialization,
            completion);

        Assert.Multiple(() =>
        {
            Assert.That(
                initialization.Task.IsCompletedSuccessfully,
                Is.True);

            Assert.That(
                completion.Task.IsCompletedSuccessfully,
                Is.True);
        });

        Assert.That(
            await initialization.Task,
            Is.True);

        IReadOnlyDictionary<string, string> response =
            await completion.Task;

        Assert.That(
            response["captchaword"],
            Is.EqualTo(VerificationToken));
    }

    #endregion

    #region Browser verification failures

    [TestCase(
        "initialization-error",
        "Unable to load or initialize the hCaptcha widget.")]
    [TestCase(
        "error",
        "hCaptcha verification encountered an error.")]
    [TestCase(
        "expired",
        "The hCaptcha verification expired. Please try again.")]
    public async Task ProcessBrowserMessage_ErrorMessage_ReportsFailure(
        string messageType,
        string expectedMessage)
    {
        var (initialization, completion) =
            CreateCompletionSources();

        ProcessMessage(
            $$"""
            {
                "verificationId": "verification-123",
                "type": "{{messageType}}"
            }
            """,
            initialization,
            completion);

        Assert.Multiple(() =>
        {
            Assert.That(
                initialization.Task.IsCompleted,
                Is.False);

            Assert.That(
                completion.Task.IsFaulted,
                Is.True);
        });

        InvalidOperationException? exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                async () =>
                {
                    await completion.Task;
                });

        Assert.That(
            exception!.Message,
            Is.EqualTo(expectedMessage));
    }

    #endregion

    #region Duplicate and stale messages

    [Test]
    public async Task ProcessBrowserMessage_DuplicateSuccess_PreservesOriginalResponse()
    {
        var (initialization, completion) =
            CreateCompletionSources();

        ProcessMessage(
            """
            {
                "verificationId": "verification-123",
                "type": "success",
                "token": "example-verification-token"
            }
            """,
            initialization,
            completion);

        ProcessMessage(
            """
            {
                "verificationId": "verification-123",
                "type": "success",
                "token": "replacement-token"
            }
            """,
            initialization,
            completion);

        Assert.That(
            completion.Task.IsCompletedSuccessfully,
            Is.True);

        IReadOnlyDictionary<string, string> response =
            await completion.Task;

        Assert.That(
            response["captchaword"],
            Is.EqualTo(VerificationToken));
    }

    [Test]
    public async Task ProcessBrowserMessage_ErrorAfterSuccess_PreservesOriginalResponse()
    {
        var (initialization, completion) =
            CreateCompletionSources();

        ProcessMessage(
            """
            {
                "verificationId": "verification-123",
                "type": "success",
                "token": "example-verification-token"
            }
            """,
            initialization,
            completion);

        ProcessMessage(
            """
            {
                "verificationId": "verification-123",
                "type": "error"
            }
            """,
            initialization,
            completion);

        Assert.That(
            completion.Task.IsCompletedSuccessfully,
            Is.True);

        IReadOnlyDictionary<string, string> response =
            await completion.Task;

        Assert.That(
            response["captchaword"],
            Is.EqualTo(VerificationToken));
    }

    [Test]
    public async Task ProcessBrowserMessage_SuccessAfterError_PreservesOriginalFailure()
    {
        var (initialization, completion) =
            CreateCompletionSources();

        ProcessMessage(
            """
            {
                "verificationId": "verification-123",
                "type": "error"
            }
            """,
            initialization,
            completion);

        ProcessMessage(
            """
            {
                "verificationId": "verification-123",
                "type": "success",
                "token": "example-verification-token"
            }
            """,
            initialization,
            completion);

        Assert.That(
            completion.Task.IsFaulted,
            Is.True);

        InvalidOperationException? exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                async () =>
                {
                    await completion.Task;
                });

        Assert.That(
            exception!.Message,
            Is.EqualTo(
                "hCaptcha verification encountered an error."));
    }

    [TestCase("initialized")]
    [TestCase("success")]
    [TestCase("initialization-error")]
    [TestCase("error")]
    [TestCase("expired")]
    public void ProcessBrowserMessage_PreviousVerificationId_IsIgnored(
        string messageType)
    {
        var (initialization, completion) =
            CreateCompletionSources();

        ProcessMessage(
            $$"""
            {
                "verificationId": "previous-verification",
                "type": "{{messageType}}",
                "token": "stale-token"
            }
            """,
            initialization,
            completion);

        Assert.Multiple(() =>
        {
            Assert.That(
                initialization.Task.IsCompleted,
                Is.False);

            Assert.That(
                completion.Task.IsCompleted,
                Is.False);
        });
    }

    #endregion
}