using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Twain.Core.API;
using Twain.Core.API.Capabilities;
using Twain.Core.API.Captcha;
using Twain.Tests.Infrastructure;

namespace Twain.Tests.API.Captcha;

/// <summary>
/// Verifies asynchronous protected CAPTCHA retry
/// forwarding, cancellation and exception propagation.
/// </summary>
[TestFixture]
[Category("Captcha")]
public sealed class CaptchaRetryAsyncTests
{
    private const string WikiUrl =
        "https://example.invalid/w/";

    #region Helpers

    private static CaptchaPendingEdit CreatePendingEdit(
        ApiEdit editor)
    {
        CaptchaEditContext context = new(
            editor.ApiURL,
            123,
            "ExampleUser",
            editor.AuthenticationSessionId,
            "Sandbox",
            456,
            789,
            "2026-12-12T10:00:00Z",
            "2026-12-12T10:05:00Z");

        CaptchaChallenge challenge = new(
            new Dictionary<string, string>
            {
                ["type"] = "question",
                ["id"] = "challenge-123",
                ["question"] = "What is two plus two?"
            });

        return new CaptchaPendingEdit(
            context,
            "Updated article text.",
            "Example edit summary",
            true,
            WatchOptions.NoChange,
            "wikitext",
            challenge);
    }

    private static CaptchaResponse CreateResponse(
        CaptchaPendingEdit pending)
    {
        return new CaptchaResponse(
            pending.Challenge,
            new Dictionary<string, string>
            {
                ["captchaid"] = pending.Challenge.Id,
                ["captchaword"] = "4"
            });
    }

    private static ApiCapabilitiesSnapshot CreateCapabilities(
        ApiEdit editor)
    {
        return new ApiCapabilitiesSnapshot(
            editor.ApiURL,
            new[]
            {
                new ApiModuleCapabilities(
                    "main",
                    new[] { "assert", "assertuser" }),

                new ApiModuleCapabilities(
                    "edit",
                    new[]
                    {
                        "baserevid",
                        "starttimestamp",
                        "createonly",
                        "nocreate"
                    })
            });
    }

    #endregion

    #region Modern asynchronous operation

    [Test]
    public async Task RetryCaptchaSaveAsync_ForwardsOriginalArguments()
    {
        ApiEdit synchronousEditor = new(WikiUrl);

        FakeApiEditModernOperations operations = new();

        AsyncApiEditModern editor = new(
            synchronousEditor,
            null!,
            operations);

        CaptchaPendingEdit pending =
            CreatePendingEdit(synchronousEditor);

        CaptchaResponse response =
            CreateResponse(pending);

        ApiCapabilitiesSnapshot capabilities =
            CreateCapabilities(synchronousEditor);

        InvalidOperationException expected = new(
            "Simulated retry failure.");

        operations.RetryCaptchaSaveExceptionFactory =
            _ => expected;

        Exception? actual =
            await Assert.ThrowsAsync<InvalidOperationException>(
                async () => await editor.RetryCaptchaSaveAsync(
                    pending,
                    response,
                    capabilities));

        Assert.Multiple(() =>
        {
            Assert.That(actual, Is.SameAs(expected));

            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                operations.RetryCaptchaSaveEditor,
                Is.SameAs(synchronousEditor));

            Assert.That(
                operations.RetryCaptchaSavePendingEdit,
                Is.SameAs(pending));

            Assert.That(
                operations.RetryCaptchaSaveResponse,
                Is.SameAs(response));

            Assert.That(
                operations.RetryCaptchaSaveCapabilities,
                Is.SameAs(capabilities));

            Assert.That(
                operations.SaveCallCount,
                Is.Zero);

            Assert.That(editor.IsActive, Is.False);
        });
    }

    [Test]
    public async Task RetryCaptchaSaveAsync_WhenCaptchaRejected_PreservesReplacementChallenge()
    {
        ApiEdit synchronousEditor = new(WikiUrl);

        FakeApiEditModernOperations operations = new();

        AsyncApiEditModern editor = new(
            synchronousEditor,
            null!,
            operations);

        CaptchaPendingEdit pending =
            CreatePendingEdit(synchronousEditor);

        CaptchaChallenge replacement = new(
            new Dictionary<string, string>
            {
                ["type"] = "question",
                ["id"] = "challenge-456",
                ["question"] = "What is three plus three?"
            });

        CaptchaException expected = new(
            synchronousEditor,
            replacement);

        operations.RetryCaptchaSaveExceptionFactory =
            _ => expected;

        CaptchaException? actual =
            await Assert.ThrowsAsync<CaptchaException>(
                async () => await editor.RetryCaptchaSaveAsync(
                    pending,
                    CreateResponse(pending),
                    CreateCapabilities(synchronousEditor)));

        Assert.That(actual, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(actual, Is.SameAs(expected));

            Assert.That(
                actual!.Challenge,
                Is.SameAs(replacement));

            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                operations.SaveCallCount,
                Is.Zero);

            Assert.That(editor.IsActive, Is.False);
        });
    }

    [Test]
    public async Task RetryCaptchaSaveAsync_PreCancelled_DoesNotSubmit()
    {
        ApiEdit synchronousEditor = new(WikiUrl);

        FakeApiEditModernOperations operations = new();

        AsyncApiEditModern editor = new(
            synchronousEditor,
            null!,
            operations);

        CaptchaPendingEdit pending =
            CreatePendingEdit(synchronousEditor);

        using CancellationTokenSource cancellation = new();

        cancellation.Cancel();

        await Assert.CatchAsync<OperationCanceledException>(
            async () => await editor.RetryCaptchaSaveAsync(
                pending,
                CreateResponse(pending),
                CreateCapabilities(synchronousEditor),
                cancellation.Token));

        Assert.Multiple(() =>
        {
            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.Zero);

            Assert.That(
                operations.SaveCallCount,
                Is.Zero);

            Assert.That(editor.IsActive, Is.False);
        });
    }

    #endregion

    #region Direct asynchronous editor

    [Test]
    public async Task DirectRetryCaptchaSaveAsync_ForwardsOriginalArguments()
    {
        ApiEdit synchronousEditor = new(WikiUrl);

        FakeApiEditModernOperations operations = new();

        AsyncApiEdit editor = new(
            synchronousEditor,
            null!,
            operations);

        CaptchaPendingEdit pending =
            CreatePendingEdit(synchronousEditor);

        CaptchaResponse response =
            CreateResponse(pending);

        ApiCapabilitiesSnapshot capabilities =
            CreateCapabilities(synchronousEditor);

        InvalidOperationException expected = new(
            "Simulated retry failure.");

        operations.RetryCaptchaSaveExceptionFactory =
            _ => expected;

        Exception? actual =
            await Assert.ThrowsAsync<InvalidOperationException>(
                async () => await editor.RetryCaptchaSaveAsync(
                    pending,
                    response,
                    capabilities));

        Assert.Multiple(() =>
        {
            Assert.That(actual, Is.SameAs(expected));

            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                operations.RetryCaptchaSaveEditor,
                Is.SameAs(synchronousEditor));

            Assert.That(
                operations.RetryCaptchaSavePendingEdit,
                Is.SameAs(pending));

            Assert.That(
                operations.RetryCaptchaSaveResponse,
                Is.SameAs(response));

            Assert.That(
                operations.RetryCaptchaSaveCapabilities,
                Is.SameAs(capabilities));

            Assert.That(
                operations.SaveCallCount,
                Is.Zero);

            Assert.That(
                editor.SynchronousEditor,
                Is.SameAs(synchronousEditor));

            Assert.That(editor.IsActive, Is.False);
        });
    }

    [Test]
    public async Task DirectRetryCaptchaSaveAsync_WhenCaptchaRejected_PreservesException()
    {
        ApiEdit synchronousEditor = new(WikiUrl);

        FakeApiEditModernOperations operations = new();

        AsyncApiEdit editor = new(
            synchronousEditor,
            null!,
            operations);

        CaptchaPendingEdit pending =
            CreatePendingEdit(synchronousEditor);

        CaptchaChallenge replacement = new(
            new Dictionary<string, string>
            {
                ["type"] = "question",
                ["id"] = "replacement-456"
            });

        CaptchaException expected = new(
            synchronousEditor,
            replacement);

        operations.RetryCaptchaSaveExceptionFactory =
            _ => expected;

        CaptchaException? actual =
            await Assert.ThrowsAsync<CaptchaException>(
                async () => await editor.RetryCaptchaSaveAsync(
                    pending,
                    CreateResponse(pending),
                    CreateCapabilities(synchronousEditor)));

        Assert.That(actual, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(actual, Is.SameAs(expected));

            Assert.That(
                actual!.Challenge,
                Is.SameAs(replacement));

            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                operations.SaveCallCount,
                Is.Zero);

            Assert.That(
                editor.SynchronousEditor,
                Is.SameAs(synchronousEditor));

            Assert.That(editor.IsActive, Is.False);
        });
    }

    [Test]
    public async Task DirectRetryCaptchaSaveAsync_PreCancelled_DoesNotSubmit()
    {
        ApiEdit synchronousEditor = new(WikiUrl);

        FakeApiEditModernOperations operations = new();

        AsyncApiEdit editor = new(
            synchronousEditor,
            null!,
            operations);

        CaptchaPendingEdit pending =
            CreatePendingEdit(synchronousEditor);

        using CancellationTokenSource cancellation = new();

        cancellation.Cancel();

        await Assert.CatchAsync<OperationCanceledException>(
            async () => await editor.RetryCaptchaSaveAsync(
                pending,
                CreateResponse(pending),
                CreateCapabilities(synchronousEditor),
                cancellation.Token));

        Assert.Multiple(() =>
        {
            Assert.That(
                operations.RetryCaptchaSaveCallCount,
                Is.Zero);

            Assert.That(
                operations.SaveCallCount,
                Is.Zero);

            Assert.That(editor.IsActive, Is.False);
        });
    }

    #endregion
}